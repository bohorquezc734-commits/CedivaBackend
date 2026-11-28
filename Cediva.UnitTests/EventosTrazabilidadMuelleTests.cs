using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cediva.Application.Caracteristicas.Muelle.Consultas.ObtenerTrazabilidadOrden;
using Cediva.Application.Caracteristicas.Muelle.DTOs;
using Cediva.Domain.Agregados.Muelle;
using Cediva.Domain.Constantes;
using Cediva.Domain.Excepciones;
using Cediva.Domain.Interfaces;
using Cediva.Domain.Utilidades;
using Xunit;

namespace Cediva.UnitTests
{
    public class EventosTrazabilidadMuelleTests
    {
        [Fact]
        public void CrearOrdenMuelle_DebeRegistrarEventoInicial_PorAlistar()
        {
            // Arrange
            var adminId = Guid.NewGuid();

            // Act
            var orden = new OrdenFacturaMuelle(
                Guid.NewGuid(),
                "FAC-2026-TR01",
                "Ferretería El Tornillo",
                "900123456-1",
                "Muelle 01",
                adminId,
                "Admin General",
                "Administrador"
            );

            // Assert
            Assert.Single(orden.EventosTrazabilidad);
            var evento = orden.EventosTrazabilidad.First();
            Assert.Equal(orden.Id, evento.OrdenFacturaMuelleId);
            Assert.Equal(TiposEventoMuelle.PorAlistar, evento.TipoEvento);
            Assert.Equal(adminId, evento.UsuarioId);
            Assert.Equal("Admin General", evento.UsuarioNombre);
            Assert.Equal("Administrador", evento.UsuarioRol);
            Assert.NotNull(evento.Detalle);
        }

        [Fact]
        public void AlistarOrden_DebeRegistrarEvento_Alistada()
        {
            // Arrange
            var orden = new OrdenFacturaMuelle(
                Guid.NewGuid(),
                "FAC-2026-TR02",
                "Distribuidora Los Andes",
                "800987654-2",
                "Muelle 02"
            );
            orden.AgregarLinea("7701234567890", 10);
            var auxiliarId = Guid.NewGuid();

            // Act
            orden.Alistar(
                "Pedro Auxiliar",
                "08:15:00",
                null,
                auxiliarId,
                "AuxiliarLogistico",
                "Mercancía alistada completamente sin discrepancias."
            );

            // Assert
            Assert.Equal(2, orden.EventosTrazabilidad.Count);
            var eventoAlistada = orden.EventosTrazabilidad.Last();
            Assert.Equal(TiposEventoMuelle.Alistada, eventoAlistada.TipoEvento);
            Assert.Equal(auxiliarId, eventoAlistada.UsuarioId);
            Assert.Equal("Pedro Auxiliar", eventoAlistada.UsuarioNombre);
            Assert.Equal("AuxiliarLogistico", eventoAlistada.UsuarioRol);
            Assert.Equal("Mercancía alistada completamente sin discrepancias.", eventoAlistada.Detalle);
        }

        [Fact]
        public void AuditarOrden_DebeRegistrarEvento_Auditada()
        {
            // Arrange
            var orden = new OrdenFacturaMuelle(
                Guid.NewGuid(),
                "FAC-2026-TR03",
                "Supertiendas La 14",
                "890123456-3",
                "Muelle 03"
            );
            orden.AgregarLinea("7701111111111", 5);
            orden.Alistar("Pedro Auxiliar", "08:15:00");
            var auditorId = Guid.NewGuid();

            // Act
            orden.Auditar(
                "Carlos Auditor",
                "09:30:00",
                new List<(string CodigoBarras, int CantidadPistoleada)> { ("7701111111111", 5) },
                auditorId,
                "AuditorBodega",
                "Verificación 100% conforme en muelle."
            );

            // Assert
            Assert.Equal(3, orden.EventosTrazabilidad.Count);
            var eventoAuditada = orden.EventosTrazabilidad.Last();
            Assert.Equal(TiposEventoMuelle.Auditada, eventoAuditada.TipoEvento);
            Assert.Equal(auditorId, eventoAuditada.UsuarioId);
            Assert.Equal("Carlos Auditor", eventoAuditada.UsuarioNombre);
            Assert.Equal("AuditorBodega", eventoAuditada.UsuarioRol);
            Assert.Equal("Verificación 100% conforme en muelle.", eventoAuditada.Detalle);
        }

        [Fact]
        public void DespacharOrden_DebeRegistrarEvento_Despachada_ConDetalleTransporte()
        {
            // Arrange
            var orden = new OrdenFacturaMuelle(
                Guid.NewGuid(),
                "FAC-2026-TR04",
                "Comercializadora Caribe",
                "811234567-4",
                "Muelle 04"
            );
            orden.AgregarLinea("7702222222222", 8);
            orden.Alistar("Pedro Auxiliar", "08:15:00");
            orden.Auditar("Carlos Auditor", "09:30:00", new List<(string, int)> { ("7702222222222", 8) });
            var despachadorId = Guid.NewGuid();

            // Act
            orden.Despachar(
                "Luis Despachador",
                "11:00:00",
                "Coordinadora Mercantil",
                "WXC987",
                "Mario Bros",
                despachadorId,
                "Supervisor",
                "Cargue verificado y sellos de seguridad instalados."
            );

            // Assert
            Assert.Equal(4, orden.EventosTrazabilidad.Count);
            var eventoDespachada = orden.EventosTrazabilidad.Last();
            Assert.Equal(TiposEventoMuelle.Despachada, eventoDespachada.TipoEvento);
            Assert.Equal(despachadorId, eventoDespachada.UsuarioId);
            Assert.Equal("Luis Despachador", eventoDespachada.UsuarioNombre);
            Assert.Equal("Supervisor", eventoDespachada.UsuarioRol);
            Assert.Equal("Cargue verificado y sellos de seguridad instalados.", eventoDespachada.Detalle);
        }

        [Fact]
        public async Task ObtenerTrazabilidadOrdenHandler_OrdenExistente_DebeRetornarLíneaDeTiempoCronologica()
        {
            // Arrange
            var fakeRepo = new FakeOrdenFacturaMuelleRepository();
            var orden = new OrdenFacturaMuelle(
                Guid.NewGuid(),
                "FAC-2026-TR05",
                "Electro Japonesa",
                "890987654-5",
                "Muelle 05",
                Guid.NewGuid(),
                "Admin Creacion",
                "Administrador"
            );
            orden.AgregarLinea("7703333333333", 4);
            orden.Alistar("Pedro Alistador", "10:00:00");
            fakeRepo.AgregarDirecto(orden);

            var handler = new ObtenerTrazabilidadOrdenHandler(fakeRepo);
            var query = new ObtenerTrazabilidadOrdenQuery(orden.Id);

            // Act
            var resultado = await handler.Handle(query, CancellationToken.None);

            // Assert
            Assert.NotNull(resultado);
            Assert.Equal(2, resultado.Count);
            Assert.Equal(TiposEventoMuelle.PorAlistar, resultado[0].TipoEvento);
            Assert.Equal(TiposEventoMuelle.Alistada, resultado[1].TipoEvento);
        }

        [Fact]
        public async Task ObtenerTrazabilidadOrdenHandler_OrdenInexistente_DebeLanzarReglaDeNegocioException()
        {
            // Arrange
            var fakeRepo = new FakeOrdenFacturaMuelleRepository();
            var handler = new ObtenerTrazabilidadOrdenHandler(fakeRepo);
            var query = new ObtenerTrazabilidadOrdenQuery(Guid.NewGuid());

            // Act & Assert
            var ex = await Assert.ThrowsAsync<ReglaDeNegocioException>(() =>
                handler.Handle(query, CancellationToken.None));

            Assert.Contains("No se encontró la orden de muelle", ex.Message);
        }

        [Fact]
        public void CrearEvento_ConNombreConcatenadoConRol_DebeSepararNombreYRolSinDuplicar()
        {
            // Arrange & Act - Prueba en EventoTrazabilidadMuelle
            var evento = new EventoTrazabilidadMuelle(
                Guid.NewGuid(),
                Guid.NewGuid(),
                TiposEventoMuelle.Auditada,
                Guid.NewGuid(),
                "Nercy Romero · Supervisor",
                null,
                DateTime.UtcNow,
                "Auditoría realizada."
            );

            // Assert
            Assert.Equal("Nercy Romero", evento.UsuarioNombre);
            Assert.Equal("Supervisor", evento.UsuarioRol);

            // Arrange & Act - Prueba en Alistar de OrdenFacturaMuelle
            var orden = new OrdenFacturaMuelle(
                Guid.NewGuid(),
                "FAC-2026-TR-ROL",
                "Cliente Test",
                "900000001",
                "Muelle 01"
            );
            orden.Alistar("Pedro Auxiliar · AuxiliarLogistico", "08:00:00");

            var eventoAlistada = orden.EventosTrazabilidad.Last();
            Assert.Equal("Pedro Auxiliar", orden.AlistadoPor);
            Assert.Equal("Pedro Auxiliar", eventoAlistada.UsuarioNombre);
            Assert.Equal("AuxiliarLogistico", eventoAlistada.UsuarioRol);
        }

        [Fact]
        public void ZonaHorariaColombia_DebeConvertirAUsuarioYFormatearHoraLocalCorrectamente()
        {
            // Arrange: 15:30:00 UTC = 10:30:00 en Colombia (UTC-5)
            var fechaUtc = new DateTime(2026, 11, 28, 15, 30, 0, DateTimeKind.Utc);

            // Act
            var horaColombia = ZonaHorariaColombia.ConvertirAUsuario(fechaUtc);
            var horaFormateada = ZonaHorariaColombia.ObtenerHoraLocalFormateada(fechaUtc);

            // Assert
            Assert.Equal(10, horaColombia.Hour);
            Assert.Equal(30, horaColombia.Minute);
            Assert.Equal(0, horaColombia.Second);
            Assert.Equal("10:30:00", horaFormateada);
        }

        private class FakeOrdenFacturaMuelleRepository : IOrdenFacturaMuelleRepository
        {
            private readonly Dictionary<Guid, OrdenFacturaMuelle> _ordenes = new();

            public void AgregarDirecto(OrdenFacturaMuelle orden)
            {
                _ordenes[orden.Id] = orden;
            }

            public Task<OrdenFacturaMuelle?> ObtenerPorId(Guid id, CancellationToken cancellationToken = default)
            {
                _ordenes.TryGetValue(id, out var orden);
                return Task.FromResult(orden);
            }

            public Task<OrdenFacturaMuelle?> ObtenerPorIdConLineas(Guid id, CancellationToken cancellationToken = default)
            {
                return ObtenerPorId(id, cancellationToken);
            }

            public Task<List<OrdenFacturaMuelle>> ObtenerTodosConLineas(CancellationToken cancellationToken = default)
            {
                return Task.FromResult(_ordenes.Values.ToList());
            }

            public Task<List<OrdenFacturaMuelle>> ObtenerTodos(CancellationToken cancellationToken = default)
            {
                return Task.FromResult(_ordenes.Values.ToList());
            }

            public Task<bool> ExisteNumeroFactura(string numeroFactura, CancellationToken cancellationToken = default)
            {
                return Task.FromResult(_ordenes.Values.Any(o => o.NumeroFactura == numeroFactura));
            }

            public Task<List<EventoTrazabilidadMuelle>> ObtenerTrazabilidadPorOrdenId(Guid ordenId, CancellationToken cancellationToken = default)
            {
                if (_ordenes.TryGetValue(ordenId, out var orden))
                {
                    return Task.FromResult(orden.EventosTrazabilidad.OrderBy(e => e.FechaHora).ToList());
                }
                return Task.FromResult(new List<EventoTrazabilidadMuelle>());
            }

            public Task Agregar(OrdenFacturaMuelle entidad, CancellationToken cancellationToken = default)
            {
                _ordenes[entidad.Id] = entidad;
                return Task.CompletedTask;
            }

            public Task Actualizar(OrdenFacturaMuelle entidad, CancellationToken cancellationToken = default)
            {
                _ordenes[entidad.Id] = entidad;
                return Task.CompletedTask;
            }

            public Task Eliminar(OrdenFacturaMuelle entidad, CancellationToken cancellationToken = default)
            {
                _ordenes.Remove(entidad.Id);
                return Task.CompletedTask;
            }

            public Task GuardarCambios(OrdenFacturaMuelle entidad, CancellationToken cancellationToken = default)
            {
                return Task.CompletedTask;
            }
        }
    }
}

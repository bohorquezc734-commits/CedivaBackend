using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cediva.Application.Caracteristicas.Autenticacion.Comandos.DesactivarUsuario;
using Cediva.Domain.Agregados.Usuario;
using Cediva.Domain.Enumeraciones;
using Cediva.Domain.Excepciones;
using Cediva.Domain.Interfaces;
using Xunit;

namespace Cediva.UnitTests
{
    public class DesactivarUsuarioTests
    {
        [Fact]
        public async Task DesactivarUsuario_Exitoso_DebeInactivarUsuarioYGuardarCambios()
        {
            // Arrange
            var repo = new FakeUsuarioRepository();
            var adminId = Guid.NewGuid();
            var usuario = new Usuario(
                Guid.NewGuid(),
                "Carlos Operario",
                "carlos@cediva.com",
                "hashPassword123",
                RolUsuario.AuxiliarLogistico
            );
            repo.AgregarDirecto(usuario);

            var handler = new DesactivarUsuarioHandler(repo);
            var comando = new DesactivarUsuarioComando(usuario.Id, adminId);

            // Act
            var resultado = await handler.Handle(comando, CancellationToken.None);

            // Assert
            Assert.True(resultado);
            Assert.False(usuario.Activo);
            Assert.True(repo.GuardarCambiosLlamado);
            Assert.True(repo.ActualizarLlamado);
        }

        [Fact]
        public async Task DesactivarUsuario_AutoDesactivacion_DebeLanzarReglaDeNegocioException()
        {
            // Arrange
            var repo = new FakeUsuarioRepository();
            var adminId = Guid.NewGuid();
            var handler = new DesactivarUsuarioHandler(repo);
            var comando = new DesactivarUsuarioComando(adminId, adminId);

            // Act & Assert
            var ex = await Assert.ThrowsAsync<ReglaDeNegocioException>(() =>
                handler.Handle(comando, CancellationToken.None));

            Assert.Contains("Un administrador no puede desactivar o eliminar su propia cuenta", ex.Message);
            Assert.False(repo.GuardarCambiosLlamado);
        }

        [Fact]
        public async Task DesactivarUsuario_UsuarioInexistente_DebeLanzarReglaDeNegocioException()
        {
            // Arrange
            var repo = new FakeUsuarioRepository();
            var adminId = Guid.NewGuid();
            var usuarioInexistenteId = Guid.NewGuid();
            var handler = new DesactivarUsuarioHandler(repo);
            var comando = new DesactivarUsuarioComando(usuarioInexistenteId, adminId);

            // Act & Assert
            var ex = await Assert.ThrowsAsync<ReglaDeNegocioException>(() =>
                handler.Handle(comando, CancellationToken.None));

            Assert.Contains("No se encontró ningún usuario", ex.Message);
            Assert.False(repo.GuardarCambiosLlamado);
        }

        [Fact]
        public async Task DesactivarUsuario_UsuarioYaInactivo_DebeLanzarReglaDeNegocioException()
        {
            // Arrange
            var repo = new FakeUsuarioRepository();
            var adminId = Guid.NewGuid();
            var usuario = new Usuario(
                Guid.NewGuid(),
                "Ana Auditora",
                "ana@cediva.com",
                "hashPassword123",
                RolUsuario.AuditorBodega
            );
            usuario.Desactivar(); // ya inactivo
            repo.AgregarDirecto(usuario);

            var handler = new DesactivarUsuarioHandler(repo);
            var comando = new DesactivarUsuarioComando(usuario.Id, adminId);

            // Act & Assert
            var ex = await Assert.ThrowsAsync<ReglaDeNegocioException>(() =>
                handler.Handle(comando, CancellationToken.None));

            Assert.Contains("ya se encuentra inactivo", ex.Message);
            Assert.False(repo.GuardarCambiosLlamado);
        }

        [Fact]
        public void Usuario_MetodosActivarYDesactivar_DebenModificarEstadoActivoCorrectamente()
        {
            // Arrange
            var usuario = new Usuario(
                Guid.NewGuid(),
                "Supervisor Logistica",
                "supervisor@cediva.com",
                "hashPassword123",
                RolUsuario.Supervisor
            );

            // Act & Assert inicial
            Assert.True(usuario.Activo);

            // Act desactivar
            usuario.Desactivar();
            Assert.False(usuario.Activo);

            // Act reactivar
            usuario.Activar();
            Assert.True(usuario.Activo);
        }

        private class FakeUsuarioRepository : IUsuarioRepository
        {
            private readonly Dictionary<Guid, Usuario> _usuarios = new();

            public bool ActualizarLlamado { get; private set; }
            public bool GuardarCambiosLlamado { get; private set; }

            public void AgregarDirecto(Usuario usuario)
            {
                _usuarios[usuario.Id] = usuario;
            }

            public Task<Usuario?> ObtenerPorId(Guid id, CancellationToken cancellationToken = default)
            {
                _usuarios.TryGetValue(id, out var usuario);
                return Task.FromResult(usuario);
            }

            public Task Actualizar(Usuario entidad, CancellationToken cancellationToken = default)
            {
                ActualizarLlamado = true;
                _usuarios[entidad.Id] = entidad;
                return Task.CompletedTask;
            }

            public Task GuardarCambios(Usuario entidad, CancellationToken cancellationToken = default)
            {
                GuardarCambiosLlamado = true;
                return Task.CompletedTask;
            }

            public Task<List<Usuario>> ObtenerTodos(CancellationToken cancellationToken = default)
            {
                return Task.FromResult(_usuarios.Values.ToList());
            }

            public Task Agregar(Usuario entidad, CancellationToken cancellationToken = default)
            {
                _usuarios[entidad.Id] = entidad;
                return Task.CompletedTask;
            }

            public Task Eliminar(Usuario entidad, CancellationToken cancellationToken = default)
            {
                _usuarios.Remove(entidad.Id);
                return Task.CompletedTask;
            }

            public Task<Usuario?> ObtenerPorEmail(string email, CancellationToken cancellationToken = default)
            {
                var usuario = _usuarios.Values.FirstOrDefault(u => u.Email.Equals(email, StringComparison.OrdinalIgnoreCase));
                return Task.FromResult(usuario);
            }

            public Task<bool> ExisteEmail(string email, CancellationToken cancellationToken = default)
            {
                var existe = _usuarios.Values.Any(u => u.Email.Equals(email, StringComparison.OrdinalIgnoreCase));
                return Task.FromResult(existe);
            }
        }
    }
}

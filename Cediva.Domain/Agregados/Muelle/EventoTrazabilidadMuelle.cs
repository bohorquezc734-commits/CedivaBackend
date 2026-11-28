using System;
using Cediva.Domain.Excepciones;
using Cediva.Domain.Utilidades;

namespace Cediva.Domain.Agregados.Muelle
{
    public class EventoTrazabilidadMuelle
    {
        public Guid Id { get; private set; }
        public Guid OrdenFacturaMuelleId { get; private set; }
        public string TipoEvento { get; private set; } = string.Empty;
        public Guid? UsuarioId { get; private set; }
        public string UsuarioNombre { get; private set; } = string.Empty;
        public string? UsuarioRol { get; private set; }
        public DateTime FechaHora { get; private set; }
        public string? Detalle { get; private set; }

        private EventoTrazabilidadMuelle() { } // Requerido por EF Core

        public EventoTrazabilidadMuelle(
            Guid id,
            Guid ordenFacturaMuelleId,
            string tipoEvento,
            Guid? usuarioId,
            string usuarioNombre,
            string? usuarioRol,
            DateTime fechaHora,
            string? detalle = null)
        {
            if (id == Guid.Empty)
                throw new ReglaDeNegocioException("El Id del evento de trazabilidad no es válido.");

            if (ordenFacturaMuelleId == Guid.Empty)
                throw new ReglaDeNegocioException("El Id de la orden de factura de muelle es obligatorio.");

            if (string.IsNullOrWhiteSpace(tipoEvento))
                throw new ReglaDeNegocioException("El tipo de evento de trazabilidad es obligatorio.");

            if (string.IsNullOrWhiteSpace(usuarioNombre))
                throw new ReglaDeNegocioException("El nombre del usuario que registra el evento es obligatorio.");

            var (nombreLimpio, rolLimpio) = FormateadorUsuario.LimpiarNombreYRol(usuarioNombre, usuarioRol);

            Id = id;
            OrdenFacturaMuelleId = ordenFacturaMuelleId;
            TipoEvento = tipoEvento.Trim();
            UsuarioId = usuarioId;
            UsuarioNombre = nombreLimpio;
            UsuarioRol = rolLimpio;
            FechaHora = fechaHora == default ? DateTime.UtcNow : fechaHora;
            Detalle = string.IsNullOrWhiteSpace(detalle) ? null : detalle.Trim();
        }
    }
}

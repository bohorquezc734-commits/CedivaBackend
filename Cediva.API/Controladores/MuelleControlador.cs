using System;
using System.Security.Claims;
using System.Threading.Tasks;
using Cediva.Application.Caracteristicas.Muelle.Comandos;
using Cediva.Application.Caracteristicas.Muelle.Consultas;
using Cediva.Application.Caracteristicas.Muelle.Consultas.ObtenerTrazabilidadOrden;
using Cediva.Domain.Constantes;
using Cediva.Domain.Utilidades;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Cediva.API.Controladores
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class MuelleControlador : ControllerBase
    {
        private readonly ISender _mediator;

        public MuelleControlador(ISender mediator)
        {
            _mediator = mediator;
        }

        [HttpGet]
        [Authorize(Roles = RolesSistema.MuelleOperativo)]
        public async Task<IActionResult> ObtenerOrdenes()
        {
            var ordenes = await _mediator.Send(new ObtenerOrdenesMuelleQuery());
            return Ok(ordenes);
        }

        [HttpGet("{id:guid}/trazabilidad")]
        [Authorize(Roles = RolesSistema.MuelleOperativo)]
        public async Task<IActionResult> ObtenerTrazabilidad(Guid id)
        {
            var trazabilidad = await _mediator.Send(new ObtenerTrazabilidadOrdenQuery(id));
            return Ok(trazabilidad);
        }

        [HttpPost]
        [Authorize(Roles = RolesSistema.AdministracionYSupervision)]
        public async Task<IActionResult> CrearOrden([FromBody] CrearOrdenMuelleCommand comando)
        {
            var (userId, userName, userRole) = ObtenerDatosUsuarioAutenticado();
            var (nombreLimpio, rolLimpio) = FormateadorUsuario.LimpiarNombreYRol(comando.UsuarioNombre ?? userName, comando.UsuarioRol ?? userRole);

            var comandoConUsuario = comando with
            {
                UsuarioId = comando.UsuarioId ?? userId,
                UsuarioNombre = nombreLimpio,
                UsuarioRol = rolLimpio
            };

            var id = await _mediator.Send(comandoConUsuario);
            return Ok(new { Mensaje = "Orden de muelle creada exitosamente en estado 'por_alistar'", Id = id });
        }

        [HttpPut("{id}/alistar")]
        [Authorize(Roles = RolesSistema.MuelleOperativo)]
        public async Task<IActionResult> AlistarOrden(Guid id, [FromBody] AlistarOrdenMuelleCommand comando)
        {
            var (userId, userName, userRole) = ObtenerDatosUsuarioAutenticado();
            var (operarioLimpio, rolLimpio) = FormateadorUsuario.LimpiarNombreYRol(comando.AlistadoPor ?? userName, comando.UsuarioRol ?? userRole);

            var comandoConId = comando with
            {
                Id = id,
                AlistadoPor = operarioLimpio,
                UsuarioId = comando.UsuarioId ?? userId,
                UsuarioRol = rolLimpio
            };
            var resultado = await _mediator.Send(comandoConId);
            return Ok(new { Mensaje = "Orden alistada exitosamente y enviada a muelle", Exito = resultado });
        }

        [HttpPut("{id}/auditar")]
        [Authorize(Roles = RolesSistema.AuditoriaYSupervision)]
        public async Task<IActionResult> AuditarOrden(Guid id, [FromBody] AuditarOrdenMuelleCommand comando)
        {
            var (userId, userName, userRole) = ObtenerDatosUsuarioAutenticado();
            var (auditorLimpio, rolLimpio) = FormateadorUsuario.LimpiarNombreYRol(comando.AuditadoPor ?? userName, comando.UsuarioRol ?? userRole);

            var comandoConId = comando with
            {
                Id = id,
                AuditadoPor = auditorLimpio,
                UsuarioId = comando.UsuarioId ?? userId,
                UsuarioRol = rolLimpio
            };
            var resultado = await _mediator.Send(comandoConId);
            return Ok(new { Mensaje = "Orden de muelle auditada exitosamente en muelle", Exito = resultado });
        }

        [HttpPut("{id}/despachar")]
        [Authorize(Roles = RolesSistema.AuditoriaYSupervision)]
        public async Task<IActionResult> DespacharOrden(Guid id, [FromBody] DespacharOrdenMuelleCommand comando)
        {
            var (userId, userName, userRole) = ObtenerDatosUsuarioAutenticado();
            var (despachadorLimpio, rolLimpio) = FormateadorUsuario.LimpiarNombreYRol(comando.DespachadoPor ?? userName, comando.UsuarioRol ?? userRole);

            var comandoConId = comando with
            {
                Id = id,
                DespachadoPor = despachadorLimpio,
                UsuarioId = comando.UsuarioId ?? userId,
                UsuarioRol = rolLimpio
            };
            var resultado = await _mediator.Send(comandoConId);
            return Ok(new { Mensaje = "Orden de muelle despachada exitosamente con transporte", Exito = resultado });
        }

        private (Guid? UsuarioId, string? UsuarioNombre, string? UsuarioRol) ObtenerDatosUsuarioAutenticado()
        {
            var idClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            Guid? usuarioId = Guid.TryParse(idClaim, out var id) ? id : null;
            var usuarioNombre = User.FindFirst(ClaimTypes.Name)?.Value ?? User.Identity?.Name;
            var usuarioRol = User.FindFirst(ClaimTypes.Role)?.Value;

            var (nombreLimpio, rolLimpio) = FormateadorUsuario.LimpiarNombreYRol(usuarioNombre, usuarioRol);

            return (usuarioId, string.IsNullOrWhiteSpace(nombreLimpio) ? null : nombreLimpio, rolLimpio);
        }
    }
}

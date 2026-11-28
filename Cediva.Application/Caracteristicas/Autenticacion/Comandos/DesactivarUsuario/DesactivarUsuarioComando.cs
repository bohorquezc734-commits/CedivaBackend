using System;
using System.Threading;
using System.Threading.Tasks;
using Cediva.Domain.Agregados.Usuario;
using Cediva.Domain.Excepciones;
using Cediva.Domain.Interfaces;
using MediatR;

namespace Cediva.Application.Caracteristicas.Autenticacion.Comandos.DesactivarUsuario
{
    public record DesactivarUsuarioComando(Guid IdUsuario, Guid IdAdminAutenticado) : IRequest<bool>;

    public class DesactivarUsuarioHandler : IRequestHandler<DesactivarUsuarioComando, bool>
    {
        private readonly IUsuarioRepository _usuarioRepository;

        public DesactivarUsuarioHandler(IUsuarioRepository usuarioRepository)
        {
            _usuarioRepository = usuarioRepository;
        }

        public async Task<bool> Handle(DesactivarUsuarioComando request, CancellationToken cancellationToken)
        {
            if (request.IdUsuario == request.IdAdminAutenticado)
                throw new ReglaDeNegocioException("Un administrador no puede desactivar o eliminar su propia cuenta de usuario.");

            var usuario = await _usuarioRepository.ObtenerPorId(request.IdUsuario, cancellationToken);
            if (usuario == null)
                throw new ReglaDeNegocioException($"No se encontró ningún usuario con el identificador '{request.IdUsuario}'.");

            if (!usuario.Activo)
                throw new ReglaDeNegocioException($"El usuario con identificador '{request.IdUsuario}' ya se encuentra inactivo.");

            usuario.Desactivar();

            await _usuarioRepository.Actualizar(usuario, cancellationToken);
            await _usuarioRepository.GuardarCambios(usuario, cancellationToken);

            return true;
        }
    }
}

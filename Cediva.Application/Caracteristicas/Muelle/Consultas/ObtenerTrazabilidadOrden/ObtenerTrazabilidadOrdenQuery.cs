using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cediva.Application.Caracteristicas.Muelle.DTOs;
using Cediva.Domain.Excepciones;
using Cediva.Domain.Interfaces;
using MediatR;

namespace Cediva.Application.Caracteristicas.Muelle.Consultas.ObtenerTrazabilidadOrden
{
    public record ObtenerTrazabilidadOrdenQuery(Guid OrdenId) : IRequest<List<EventoTrazabilidadDto>>;

    public class ObtenerTrazabilidadOrdenHandler : IRequestHandler<ObtenerTrazabilidadOrdenQuery, List<EventoTrazabilidadDto>>
    {
        private readonly IOrdenFacturaMuelleRepository _repository;

        public ObtenerTrazabilidadOrdenHandler(IOrdenFacturaMuelleRepository repository)
        {
            _repository = repository;
        }

        public async Task<List<EventoTrazabilidadDto>> Handle(ObtenerTrazabilidadOrdenQuery request, CancellationToken cancellationToken)
        {
            var orden = await _repository.ObtenerPorId(request.OrdenId, cancellationToken);
            if (orden == null)
                throw new ReglaDeNegocioException($"No se encontró la orden de muelle con identificador '{request.OrdenId}'.");

            var eventos = await _repository.ObtenerTrazabilidadPorOrdenId(request.OrdenId, cancellationToken);

            return eventos.Select(e => new EventoTrazabilidadDto(
                e.Id,
                e.OrdenFacturaMuelleId,
                e.TipoEvento,
                e.UsuarioId,
                e.UsuarioNombre,
                e.UsuarioRol,
                e.FechaHora,
                e.Detalle
            )).ToList();
        }
    }
}

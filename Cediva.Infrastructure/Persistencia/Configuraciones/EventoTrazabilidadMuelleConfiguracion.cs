using Cediva.Domain.Agregados.Muelle;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cediva.Infrastructure.Persistencia.Configuraciones
{
    public class EventoTrazabilidadMuelleConfiguracion : IEntityTypeConfiguration<EventoTrazabilidadMuelle>
    {
        public void Configure(EntityTypeBuilder<EventoTrazabilidadMuelle> builder)
        {
            builder.ToTable("EventosTrazabilidadMuelle");

            builder.HasKey(e => e.Id);

            // Requerimiento: ValueGeneratedNever para inserción explícita de eventos inmutables
            builder.Property(e => e.Id)
                .ValueGeneratedNever();

            builder.Property(e => e.OrdenFacturaMuelleId)
                .IsRequired();

            builder.Property(e => e.TipoEvento)
                .HasMaxLength(50)
                .IsRequired();

            builder.Property(e => e.UsuarioNombre)
                .HasMaxLength(150)
                .IsRequired();

            builder.Property(e => e.UsuarioRol)
                .HasMaxLength(50);

            builder.Property(e => e.FechaHora)
                .IsRequired();

            builder.Property(e => e.Detalle)
                .HasMaxLength(500);

            // Índices para optimizar consultas de auditoría y línea de tiempo
            builder.HasIndex(e => e.OrdenFacturaMuelleId);
            builder.HasIndex(e => e.FechaHora);
            builder.HasIndex(e => new { e.OrdenFacturaMuelleId, e.FechaHora });
        }
    }
}

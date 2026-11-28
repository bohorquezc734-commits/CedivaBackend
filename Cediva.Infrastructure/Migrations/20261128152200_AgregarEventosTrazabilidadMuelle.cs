using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Cediva.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AgregarEventosTrazabilidadMuelle : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "EventosTrazabilidadMuelle",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OrdenFacturaMuelleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TipoEvento = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    UsuarioId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    UsuarioNombre = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    UsuarioRol = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    FechaHora = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Detalle = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EventosTrazabilidadMuelle", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EventosTrazabilidadMuelle_OrdenesFacturasMuelle_OrdenFacturaMuelleId",
                        column: x => x.OrdenFacturaMuelleId,
                        principalTable: "OrdenesFacturasMuelle",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_EventosTrazabilidadMuelle_FechaHora",
                table: "EventosTrazabilidadMuelle",
                column: "FechaHora");

            migrationBuilder.CreateIndex(
                name: "IX_EventosTrazabilidadMuelle_OrdenFacturaMuelleId",
                table: "EventosTrazabilidadMuelle",
                column: "OrdenFacturaMuelleId");

            migrationBuilder.CreateIndex(
                name: "IX_EventosTrazabilidadMuelle_OrdenFacturaMuelleId_FechaHora",
                table: "EventosTrazabilidadMuelle",
                columns: new[] { "OrdenFacturaMuelleId", "FechaHora" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "EventosTrazabilidadMuelle");
        }
    }
}

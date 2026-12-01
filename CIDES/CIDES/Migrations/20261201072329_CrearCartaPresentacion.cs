using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CIDES.Migrations
{
    /// <inheritdoc />
    public partial class CrearCartaPresentacion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CartasPresentacion",
                columns: table => new
                {
                    IdCarta = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdAsignacion = table.Column<int>(type: "int", nullable: false),
                    FechaGeneracion = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETDATE()"),
                    Estado = table.Column<string>(type: "nvarchar(max)", nullable: false, defaultValue: "Generada"),
                    FechaEnvio = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FechaRecepcion = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CartasPresentacion", x => x.IdCarta);
                    table.ForeignKey(
                        name: "FK_CartasPresentacion_AsignacionesVoluntarios_IdAsignacion",
                        column: x => x.IdAsignacion,
                        principalTable: "AsignacionesVoluntarios",
                        principalColumn: "IdAsignacion",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CartasPresentacion_IdAsignacion",
                table: "CartasPresentacion",
                column: "IdAsignacion");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CartasPresentacion");
        }
    }
}

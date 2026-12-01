using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CIDES.Migrations
{
    /// <inheritdoc />
    public partial class Horario : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Horarios",
                columns: table => new
                {
                    IdHorario = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdAsignacion = table.Column<int>(type: "int", nullable: false),
                    DiaSemana = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    HoraInicio = table.Column<TimeSpan>(type: "time", nullable: false),
                    HoraFin = table.Column<TimeSpan>(type: "time", nullable: false),
                    Estado = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Horarios", x => x.IdHorario);
                    table.CheckConstraint("CK_Horarios_Horas", "[HoraFin] > [HoraInicio]");
                    table.ForeignKey(
                        name: "FK_Horarios_AsignacionesVoluntarios_IdAsignacion",
                        column: x => x.IdAsignacion,
                        principalTable: "AsignacionesVoluntarios",
                        principalColumn: "IdAsignacion",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Horarios_IdAsignacion",
                table: "Horarios",
                column: "IdAsignacion");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Horarios");
        }
    }
}

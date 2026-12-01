using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CIDES.Migrations
{
    /// <inheritdoc />
    public partial class CrearAsignacionVoluntarios : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AsignacionesVoluntarios",
                columns: table => new
                {
                    IdAsignacion = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdVoluntario = table.Column<int>(type: "int", nullable: false),
                    IdInstitucion = table.Column<int>(type: "int", nullable: false),
                    IdGradoSeccion = table.Column<int>(type: "int", nullable: true),
                    Estado = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AsignacionesVoluntarios", x => x.IdAsignacion);
                    table.ForeignKey(
                        name: "FK_AsignacionesVoluntarios_GradosSecciones_IdGradoSeccion",
                        column: x => x.IdGradoSeccion,
                        principalTable: "GradosSecciones",
                        principalColumn: "IdGradoSeccion",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AsignacionesVoluntarios_Instituciones_IdInstitucion",
                        column: x => x.IdInstitucion,
                        principalTable: "Instituciones",
                        principalColumn: "IdInstitucion",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AsignacionesVoluntarios_Voluntarios_IdVoluntario",
                        column: x => x.IdVoluntario,
                        principalTable: "Voluntarios",
                        principalColumn: "IdVoluntario",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AsignacionesVoluntarios_IdGradoSeccion",
                table: "AsignacionesVoluntarios",
                column: "IdGradoSeccion");

            migrationBuilder.CreateIndex(
                name: "IX_AsignacionesVoluntarios_IdInstitucion",
                table: "AsignacionesVoluntarios",
                column: "IdInstitucion");

            migrationBuilder.CreateIndex(
                name: "IX_AsignacionesVoluntarios_IdVoluntario",
                table: "AsignacionesVoluntarios",
                column: "IdVoluntario");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AsignacionesVoluntarios");
        }
    }
}

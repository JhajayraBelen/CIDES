using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CIDES.Migrations
{
    /// <inheritdoc />
    public partial class CrearAlumnos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Alumnos",
                columns: table => new
                {
                    IdAlumno = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DNI = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Nombres = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Apellidos = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    IdGradoSeccion = table.Column<int>(type: "int", nullable: false),
                    Estado = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Alumnos", x => x.IdAlumno);
                    table.ForeignKey(
                        name: "FK_Alumnos_GradosSecciones_IdGradoSeccion",
                        column: x => x.IdGradoSeccion,
                        principalTable: "GradosSecciones",
                        principalColumn: "IdGradoSeccion",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Alumnos_DNI",
                table: "Alumnos",
                column: "DNI",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Alumnos_IdGradoSeccion",
                table: "Alumnos",
                column: "IdGradoSeccion");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Alumnos");
        }
    }
}

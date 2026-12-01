using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CIDES.Migrations
{
    /// <inheritdoc />
    public partial class GradosSecciones : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "GradosSecciones",
                columns: table => new
                {
                    IdGradoSeccion = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Grado = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Seccion = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    IdInstitucion = table.Column<int>(type: "int", nullable: false),
                    Estado = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GradosSecciones", x => x.IdGradoSeccion);
                    table.ForeignKey(
                        name: "FK_GradosSecciones_Instituciones_IdInstitucion",
                        column: x => x.IdInstitucion,
                        principalTable: "Instituciones",
                        principalColumn: "IdInstitucion",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_GradosSecciones_Grado_Seccion_IdInstitucion",
                table: "GradosSecciones",
                columns: new[] { "Grado", "Seccion", "IdInstitucion" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_GradosSecciones_IdInstitucion",
                table: "GradosSecciones",
                column: "IdInstitucion");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "GradosSecciones");
        }
    }
}

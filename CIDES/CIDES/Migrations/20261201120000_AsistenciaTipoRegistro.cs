using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CIDES.Migrations
{
    /// <inheritdoc />
    public partial class AsistenciaTipoRegistro : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "TipoRegistro",
                table: "Asistencias",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Asistencia");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "TipoRegistro",
                table: "Asistencias");
        }
    }
}

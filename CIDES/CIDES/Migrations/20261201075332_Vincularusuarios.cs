using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CIDES.Migrations
{
    /// <inheritdoc />
    public partial class Vincularusuarios : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "IdUsuario",
                table: "Voluntarios",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "IdEncargado",
                table: "Instituciones",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Voluntarios_IdUsuario",
                table: "Voluntarios",
                column: "IdUsuario",
                unique: true,
                filter: "[IdUsuario] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Instituciones_IdEncargado",
                table: "Instituciones",
                column: "IdEncargado",
                unique: true,
                filter: "[IdEncargado] IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_Instituciones_Usuarios_IdEncargado",
                table: "Instituciones",
                column: "IdEncargado",
                principalTable: "Usuarios",
                principalColumn: "IdUsuario",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Voluntarios_Usuarios_IdUsuario",
                table: "Voluntarios",
                column: "IdUsuario",
                principalTable: "Usuarios",
                principalColumn: "IdUsuario",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Instituciones_Usuarios_IdEncargado",
                table: "Instituciones");

            migrationBuilder.DropForeignKey(
                name: "FK_Voluntarios_Usuarios_IdUsuario",
                table: "Voluntarios");

            migrationBuilder.DropIndex(
                name: "IX_Voluntarios_IdUsuario",
                table: "Voluntarios");

            migrationBuilder.DropIndex(
                name: "IX_Instituciones_IdEncargado",
                table: "Instituciones");

            migrationBuilder.DropColumn(
                name: "IdUsuario",
                table: "Voluntarios");

            migrationBuilder.DropColumn(
                name: "IdEncargado",
                table: "Instituciones");
        }
    }
}

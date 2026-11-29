using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PersonajesApi.Migrations
{
    /// <inheritdoc />
    public partial class AgregarRolUsuario : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
             migrationBuilder.AddColumn<string>(
            name: "Rol",
            table: "Usuarios",
            type: "longtext",
            nullable: false,
            defaultValueSql: "('Usuario')")
            .Annotation("MySql:CharSet", "utf8mb4");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Rol",
                table: "Usuarios");
        }
    }
}

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TruekeBogotaSolidario.Datos.Migraciones
{
    /// <inheritdoc />
    public partial class PublicacionesConExistencias : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Todo lo anterior son objetos únicos o ventas de una unidad: Cantidad = 1.
            migrationBuilder.AddColumn<int>(
                name: "Cantidad",
                table: "Transacciones",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "Cantidad",
                table: "Solicitudes",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "UnidadesApartadas",
                table: "Publicaciones",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "UnidadesDisponibles",
                table: "Publicaciones",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "UnidadesVendidas",
                table: "Publicaciones",
                type: "integer",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Cantidad",
                table: "Transacciones");

            migrationBuilder.DropColumn(
                name: "Cantidad",
                table: "Solicitudes");

            migrationBuilder.DropColumn(
                name: "UnidadesApartadas",
                table: "Publicaciones");

            migrationBuilder.DropColumn(
                name: "UnidadesDisponibles",
                table: "Publicaciones");

            migrationBuilder.DropColumn(
                name: "UnidadesVendidas",
                table: "Publicaciones");
        }
    }
}

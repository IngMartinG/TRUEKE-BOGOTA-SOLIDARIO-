using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TruekeBogotaSolidario.Datos.Migraciones
{
    /// <inheritdoc />
    public partial class AjusteDeVentaAceptada : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "AjusteCantidad",
                table: "Solicitudes",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "AjustePrecioCop",
                table: "Solicitudes",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "AjustePropuestoPorDuenio",
                table: "Solicitudes",
                type: "boolean",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Ajustes",
                table: "Solicitudes",
                type: "integer",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AjusteCantidad",
                table: "Solicitudes");

            migrationBuilder.DropColumn(
                name: "AjustePrecioCop",
                table: "Solicitudes");

            migrationBuilder.DropColumn(
                name: "AjustePropuestoPorDuenio",
                table: "Solicitudes");

            migrationBuilder.DropColumn(
                name: "Ajustes",
                table: "Solicitudes");
        }
    }
}

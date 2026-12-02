using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TruekeBogotaSolidario.Datos.Migraciones
{
    /// <inheritdoc />
    public partial class ReactivacionDeInactivos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "AvisosReactivacion",
                table: "Usuarios",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<bool>(
                name: "BonoRegresoOtorgado",
                table: "Usuarios",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "ReactivacionEnviadoUtc",
                table: "Usuarios",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ReactivacionEnviados",
                table: "Usuarios",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "UltimaActividadUtc",
                table: "Usuarios",
                type: "timestamp with time zone",
                nullable: true);

            // Relleno honesto: el último ingreso conocido es la sesión más reciente que quede (los refrescos viejos se purgan);
            // sin ninguna, la cuenta empieza a contar desde hoy. Así nadie recibe un "hace 100 días" que no podamos comprobar,
            // ni recibe un recordatorio quien entró hace poco.
            migrationBuilder.Sql("""
                UPDATE "Usuarios" u
                SET "UltimaActividadUtc" = COALESCE((SELECT MAX(s."CreadoUtc") FROM "SesionesRefresh" s WHERE s."UsuarioId" = u."Id"), NOW());
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AvisosReactivacion",
                table: "Usuarios");

            migrationBuilder.DropColumn(
                name: "BonoRegresoOtorgado",
                table: "Usuarios");

            migrationBuilder.DropColumn(
                name: "ReactivacionEnviadoUtc",
                table: "Usuarios");

            migrationBuilder.DropColumn(
                name: "ReactivacionEnviados",
                table: "Usuarios");

            migrationBuilder.DropColumn(
                name: "UltimaActividadUtc",
                table: "Usuarios");
        }
    }
}

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TruekeBogotaSolidario.Datos.Migraciones
{
    /// <inheritdoc />
    public partial class RepublicarPausadas : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Las publicaciones ya no se pausan solas (D-023): las que se habían pausado vuelven al catálogo.
            migrationBuilder.Sql("""
                UPDATE "Publicaciones"
                SET "Estado" = 'Disponible', "DisponibilidadPedidaUtc" = NULL, "DisponibilidadConfirmadaUtc" = now()
                WHERE "Estado" = 'Pausada';
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}

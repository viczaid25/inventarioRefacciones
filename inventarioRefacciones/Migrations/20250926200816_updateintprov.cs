using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace inventarioRefacciones.Migrations
{
    /// <inheritdoc />
    public partial class updateintprov : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
        UPDATE INV_PO_ALERTA_DET
          SET CANTIDAD_PO    = FLOOR(CANTIDAD_PO),
              CANT_RECIBIDA  = FLOOR(CANT_RECIBIDA),
              CANT_PENDIENTE = FLOOR(CANT_PENDIENTE);
    ");

            migrationBuilder.AlterColumn<int>(
                name: "CANTIDAD_PO",
                table: "INV_PO_ALERTA_DET",
                type: "int",
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,2)",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "CANT_RECIBIDA",
                table: "INV_PO_ALERTA_DET",
                type: "int",
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,2)",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "CANT_PENDIENTE",
                table: "INV_PO_ALERTA_DET",
                type: "int",
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,2)",
                oldNullable: true);
        }


        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}

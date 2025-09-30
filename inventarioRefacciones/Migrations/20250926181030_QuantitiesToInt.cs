using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace inventarioRefacciones.Migrations
{
    /// <inheritdoc />
    public partial class QuantitiesToInt : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // 1) Limpia decimales → ENTERO (elige TRUNCATE/FLOOR o ROUND)
            migrationBuilder.Sql(@"
        -- Inventario
        UPDATE TU_TABLA_INVENTARIO
          SET EXISTENCIA = FLOOR(EXISTENCIA), 
              [MAX] = FLOOR([MAX]), 
              [MIN] = FLOOR([MIN]), 
              POC = FLOOR(POC);

        -- Movimientos
        UPDATE INV_MOVIMIENTOS
          SET CANTIDAD = FLOOR(CANTIDAD),
              EXI_ANTES = FLOOR(EXI_ANTES),
              EXI_DESPUES = FLOOR(EXI_DESPUES);

        -- Surtido Detalle
        UPDATE INV_SURTIDO_DET
          SET CANTIDAD = FLOOR(CANTIDAD);
    ");

            // 2) Cambia tipos a int (o decimal(18,0) si prefieres)
            migrationBuilder.AlterColumn<int>(
                name: "EXISTENCIA",
                table: "TU_TABLA_INVENTARIO",
                type: "int",
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,2)",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "MAX",
                table: "TU_TABLA_INVENTARIO",
                type: "int",
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,2)",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "MIN",
                table: "TU_TABLA_INVENTARIO",
                type: "int",
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,2)",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "POC",
                table: "TU_TABLA_INVENTARIO",
                type: "int",
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,2)",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "CANTIDAD",
                table: "INV_MOVIMIENTOS",
                type: "int",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,2)");

            migrationBuilder.AlterColumn<int>(
                name: "EXI_ANTES",
                table: "INV_MOVIMIENTOS",
                type: "int",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,2)");

            migrationBuilder.AlterColumn<int>(
                name: "EXI_DESPUES",
                table: "INV_MOVIMIENTOS",
                type: "int",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,2)");

            migrationBuilder.AlterColumn<int>(
                name: "CANTIDAD",
                table: "INV_SURTIDO_DET",
                type: "int",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,2)");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // (opcional) revertir a decimal(18,2) si fuera necesario
        }


    }
}

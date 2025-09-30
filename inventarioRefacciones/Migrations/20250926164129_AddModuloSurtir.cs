using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace inventarioRefacciones.Migrations
{
    /// <inheritdoc />
    public partial class AddModuloSurtir : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "INV_SURTIDO",
                columns: table => new
                {
                    ID_SURTIDO = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FOLIO = table.Column<string>(type: "varchar(40)", maxLength: 40, nullable: true),
                    USUARIO = table.Column<string>(type: "varchar(255)", maxLength: 255, nullable: true),
                    FECHA = table.Column<DateTime>(type: "datetime2", nullable: false),
                    STATUS = table.Column<string>(type: "varchar(15)", maxLength: 15, nullable: false),
                    COMENTARIOS = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_INV_SURTIDO", x => x.ID_SURTIDO);
                });

            migrationBuilder.CreateTable(
                name: "INV_SURTIDO_DET",
                columns: table => new
                {
                    ID_DET = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SURTIDO_ID = table.Column<int>(type: "int", nullable: false),
                    ITEM_ID = table.Column<int>(type: "int", nullable: false),
                    CANTIDAD = table.Column<int>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    COMENTARIOS = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_INV_SURTIDO_DET", x => x.ID_DET);
                    table.ForeignKey(
                        name: "FK_INV_SURTIDO_DET_INV_SURTIDO_SURTIDO_ID",
                        column: x => x.SURTIDO_ID,
                        principalTable: "INV_SURTIDO",
                        principalColumn: "ID_SURTIDO",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_INV_SURTIDO_DET_TU_TABLA_INVENTARIO_ITEM_ID",
                        column: x => x.ITEM_ID,
                        principalTable: "TU_TABLA_INVENTARIO",
                        principalColumn: "ID_NO",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_INV_SURTIDO_STATUS",
                table: "INV_SURTIDO",
                column: "STATUS");

            migrationBuilder.CreateIndex(
                name: "IX_INV_SURTIDO_USUARIO",
                table: "INV_SURTIDO",
                column: "USUARIO");

            migrationBuilder.CreateIndex(
                name: "IX_INV_SURTIDO_DET_ITEM_ID",
                table: "INV_SURTIDO_DET",
                column: "ITEM_ID");

            migrationBuilder.CreateIndex(
                name: "IX_INV_SURTIDO_DET_SURTIDO_ID_ITEM_ID",
                table: "INV_SURTIDO_DET",
                columns: new[] { "SURTIDO_ID", "ITEM_ID" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "INV_SURTIDO_DET");

            migrationBuilder.DropTable(
                name: "INV_SURTIDO");
        }
    }
}

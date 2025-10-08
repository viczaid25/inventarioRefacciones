using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace inventarioRefacciones.Migrations
{
    /// <inheritdoc />
    public partial class PoControl_Init : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "INV_PO_CONTROL",
                columns: table => new
                {
                    PO = table.Column<string>(type: "varchar(255)", maxLength: 255, nullable: false),
                    ADDSTOCK_DONE = table.Column<bool>(type: "bit", nullable: false),
                    ADDSTOCK_USER = table.Column<string>(type: "varchar(255)", nullable: true),
                    ADDSTOCK_DATE = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CREATE_ALLOWED = table.Column<bool>(type: "bit", nullable: false),
                    MISSING_COUNT = table.Column<int>(type: "int", nullable: false),
                    CREATE_USED = table.Column<bool>(type: "bit", nullable: false),
                    CREATE_USER = table.Column<string>(type: "varchar(255)", nullable: true),
                    CREATE_DATE = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ROWVERSION = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_INV_PO_CONTROL", x => x.PO);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "INV_PO_CONTROL");
        }
    }
}

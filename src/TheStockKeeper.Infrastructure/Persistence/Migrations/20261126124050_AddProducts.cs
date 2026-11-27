using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TheStockKeeper.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261126124050_AddProducts : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Products",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Name = table.Column<string>(type: "text", nullable: false),
                QuantityInStorage = table.Column<int>(type: "integer", nullable: false),
                BuyPrice = table.Column<decimal>(
                    type: "numeric(18,2)",
                    precision: 18,
                    scale: 2,
                    nullable: false
                ),
                SellPrice = table.Column<decimal>(
                    type: "numeric(18,2)",
                    precision: 18,
                    scale: 2,
                    nullable: false
                ),
                Note = table.Column<string>(type: "text", nullable: true),
                LastRestock = table.Column<DateOnly>(type: "date", nullable: true),
                NextRestock = table.Column<DateOnly>(type: "date", nullable: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Products", x => x.Id);
            }
        );
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "Products");
    }
}

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace TheStockKeeper.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261127121223_AddDocumentCountersAndProductVersion : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "DocumentCounters",
            columns: table => new
            {
                Kind = table.Column<string>(type: "text", nullable: false),
                Last = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_DocumentCounters", x => x.Kind);
            });

        migrationBuilder.InsertData(
            table: "DocumentCounters",
            columns: new[] { "Kind", "Last" },
            values: new object[,]
            {
                { "amendment", 0 },
                { "invoice", 0 },
                { "sale", 0 }
            });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "DocumentCounters");
    }
}

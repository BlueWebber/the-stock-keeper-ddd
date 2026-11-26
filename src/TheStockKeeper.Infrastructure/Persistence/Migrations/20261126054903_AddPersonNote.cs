using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TheStockKeeper.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261126054903_AddPersonNote : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "Note",
            table: "Person",
            type: "text",
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "Note",
            table: "Person");
    }
}

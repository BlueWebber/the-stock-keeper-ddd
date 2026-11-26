using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TheStockKeeper.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261126055156_RenamePersonToPeople : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropPrimaryKey(
            name: "PK_Person",
            table: "Person");

        migrationBuilder.RenameTable(
            name: "Person",
            newName: "People");

        migrationBuilder.AddPrimaryKey(
            name: "PK_People",
            table: "People",
            column: "Id");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropPrimaryKey(
            name: "PK_People",
            table: "People");

        migrationBuilder.RenameTable(
            name: "People",
            newName: "Person");

        migrationBuilder.AddPrimaryKey(
            name: "PK_Person",
            table: "Person",
            column: "Id");
    }
}

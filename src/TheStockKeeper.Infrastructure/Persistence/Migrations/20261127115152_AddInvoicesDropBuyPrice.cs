using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TheStockKeeper.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261127115152_AddInvoicesDropBuyPrice : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "BuyPrice",
            table: "Products");

        migrationBuilder.CreateTable(
            name: "Invoices",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                SellNumber = table.Column<int>(type: "integer", nullable: true),
                BuyNumber = table.Column<string>(type: "text", nullable: true),
                IssueDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                CounterpartyId = table.Column<Guid>(type: "uuid", nullable: false),
                Net = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                Tax = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                Total = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                Snapshot = table.Column<string>(type: "jsonb", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Invoices", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "InvoiceLines",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                ParentId = table.Column<Guid>(type: "uuid", nullable: false),
                LineNumber = table.Column<int>(type: "integer", nullable: false),
                ProductId = table.Column<Guid>(type: "uuid", nullable: false),
                Quantity = table.Column<int>(type: "integer", nullable: false),
                UnitPrice = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                Discount = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                TaxRate = table.Column<decimal>(type: "numeric(5,4)", precision: 5, scale: 4, nullable: false),
                Gross = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                Net = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                Tax = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                Total = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                Snapshot = table.Column<string>(type: "jsonb", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_InvoiceLines", x => x.Id);
                table.ForeignKey(
                    name: "FK_InvoiceLines_Invoices_ParentId",
                    column: x => x.ParentId,
                    principalTable: "Invoices",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_InvoiceLines_Products_ProductId",
                    column: x => x.ProductId,
                    principalTable: "Products",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_InvoiceLines_ParentId_LineNumber",
            table: "InvoiceLines",
            columns: new[] { "ParentId", "LineNumber" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_InvoiceLines_ParentId_ProductId",
            table: "InvoiceLines",
            columns: new[] { "ParentId", "ProductId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_InvoiceLines_ProductId",
            table: "InvoiceLines",
            column: "ProductId");

        migrationBuilder.CreateIndex(
            name: "IX_Invoices_SellNumber",
            table: "Invoices",
            column: "SellNumber",
            unique: true,
            filter: "\"SellNumber\" IS NOT NULL");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "InvoiceLines");

        migrationBuilder.DropTable(
            name: "Invoices");

        migrationBuilder.AddColumn<decimal>(
            name: "BuyPrice",
            table: "Products",
            type: "numeric(18,2)",
            precision: 18,
            scale: 2,
            nullable: false,
            defaultValue: 0m);
    }
}

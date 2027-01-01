using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Erp.Infra.Data.Migrations;

/// <inheritdoc />
public partial class AddCostAndMarkup : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<decimal>(
            name: "AddedTaxes",
            table: "SuppliersPurchasing",
            type: "numeric(18,2)",
            precision: 18,
            scale: 2,
            nullable: false,
            defaultValue: 0m);

        migrationBuilder.AddColumn<decimal>(
            name: "Discount",
            table: "SuppliersPurchasing",
            type: "numeric(18,2)",
            precision: 18,
            scale: 2,
            nullable: false,
            defaultValue: 0m);

        migrationBuilder.AddColumn<decimal>(
            name: "Freight",
            table: "SuppliersPurchasing",
            type: "numeric(18,2)",
            precision: 18,
            scale: 2,
            nullable: false,
            defaultValue: 0m);

        migrationBuilder.AddColumn<decimal>(
            name: "RecoverableTaxes",
            table: "SuppliersPurchasing",
            type: "numeric(18,2)",
            precision: 18,
            scale: 2,
            nullable: false,
            defaultValue: 0m);

        migrationBuilder.AddColumn<DateTime>(
            name: "AcquiredAt",
            table: "StockTransferItems",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<decimal>(
            name: "UnitNetCost",
            table: "StockTransferItems",
            type: "numeric(18,4)",
            precision: 18,
            scale: 4,
            nullable: true);

        migrationBuilder.AddColumn<decimal>(
            name: "UnitRealCost",
            table: "StockTransferItems",
            type: "numeric(18,4)",
            precision: 18,
            scale: 4,
            nullable: true);

        migrationBuilder.AddColumn<DateTime>(
            name: "AverageEntryAt",
            table: "Stocks",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<decimal>(
            name: "NetCost",
            table: "Stocks",
            type: "numeric(18,4)",
            precision: 18,
            scale: 4,
            nullable: true);

        migrationBuilder.AddColumn<decimal>(
            name: "RealCost",
            table: "Stocks",
            type: "numeric(18,4)",
            precision: 18,
            scale: 4,
            nullable: true);

        migrationBuilder.AddColumn<decimal>(
            name: "MarkupPercent",
            table: "Products",
            type: "numeric(6,2)",
            precision: 6,
            scale: 2,
            nullable: true);

        migrationBuilder.AddColumn<decimal>(
            name: "UnitNetCost",
            table: "OrderItems",
            type: "numeric(18,4)",
            precision: 18,
            scale: 4,
            nullable: true);

        migrationBuilder.AddColumn<decimal>(
            name: "UnitRealCost",
            table: "OrderItems",
            type: "numeric(18,4)",
            precision: 18,
            scale: 4,
            nullable: true);

        migrationBuilder.AddColumn<decimal>(
            name: "MarkupPercent",
            table: "Categories",
            type: "numeric(6,2)",
            precision: 6,
            scale: 2,
            nullable: true);

        // Saldos existentes: custo médio estimado pelas compras já registradas na loja. As vendas antigas
        // ficam sem custo, porque o valor daquele momento não foi guardado.
        migrationBuilder.Sql("""
            UPDATE "Stocks" s
            SET "RealCost" = c.cost, "NetCost" = c.cost, "AverageEntryAt" = c.last_entry
            FROM (
                SELECT "CompanyId", "ProductId",
                       ROUND(SUM("Quantity" * "UnitPrice") / SUM("Quantity"), 4) AS cost,
                       MAX("CreatedAt") AS last_entry
                FROM "SuppliersPurchasing"
                GROUP BY "CompanyId", "ProductId"
            ) c
            WHERE s."CompanyId" = c."CompanyId" AND s."ProductId" = c."ProductId" AND c.cost > 0;

            UPDATE "Stocks" SET "AverageEntryAt" = "CreatedAt" WHERE "AverageEntryAt" IS NULL;
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "AddedTaxes",
            table: "SuppliersPurchasing");

        migrationBuilder.DropColumn(
            name: "Discount",
            table: "SuppliersPurchasing");

        migrationBuilder.DropColumn(
            name: "Freight",
            table: "SuppliersPurchasing");

        migrationBuilder.DropColumn(
            name: "RecoverableTaxes",
            table: "SuppliersPurchasing");

        migrationBuilder.DropColumn(
            name: "AcquiredAt",
            table: "StockTransferItems");

        migrationBuilder.DropColumn(
            name: "UnitNetCost",
            table: "StockTransferItems");

        migrationBuilder.DropColumn(
            name: "UnitRealCost",
            table: "StockTransferItems");

        migrationBuilder.DropColumn(
            name: "AverageEntryAt",
            table: "Stocks");

        migrationBuilder.DropColumn(
            name: "NetCost",
            table: "Stocks");

        migrationBuilder.DropColumn(
            name: "RealCost",
            table: "Stocks");

        migrationBuilder.DropColumn(
            name: "MarkupPercent",
            table: "Products");

        migrationBuilder.DropColumn(
            name: "UnitNetCost",
            table: "OrderItems");

        migrationBuilder.DropColumn(
            name: "UnitRealCost",
            table: "OrderItems");

        migrationBuilder.DropColumn(
            name: "MarkupPercent",
            table: "Categories");
    }
}

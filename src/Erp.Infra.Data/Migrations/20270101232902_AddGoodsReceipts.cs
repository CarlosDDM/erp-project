using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Erp.Infra.Data.Migrations;

/// <inheritdoc />
public partial class AddGoodsReceipts : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>(
            name: "CheckGoods",
            table: "SystemOptions",
            type: "boolean",
            nullable: true);

        migrationBuilder.AlterColumn<decimal>(
            name: "UnitPrice",
            table: "SuppliersPurchasing",
            type: "numeric(18,6)",
            precision: 18,
            scale: 6,
            nullable: false,
            oldClrType: typeof(decimal),
            oldType: "numeric(18,2)",
            oldPrecision: 18,
            oldScale: 2);

        migrationBuilder.AddColumn<decimal>(
            name: "Amount",
            table: "SuppliersPurchasing",
            type: "numeric(18,2)",
            precision: 18,
            scale: 2,
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "ReceiptId",
            table: "SuppliersPurchasing",
            type: "integer",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "GoodsReceipts",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                ClientId = table.Column<Guid>(type: "uuid", nullable: false),
                CompanyId = table.Column<int>(type: "integer", nullable: false),
                SupplierId = table.Column<int>(type: "integer", nullable: false),
                Number = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                Series = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                IssuedOn = table.Column<DateOnly>(type: "date", nullable: true),
                ArrivedOn = table.Column<DateOnly>(type: "date", nullable: true),
                Note = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                Freight = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                Discount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                AddedTaxes = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                RecoverableTaxes = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                Round = table.Column<int>(type: "integer", nullable: false),
                CreatedByUserId = table.Column<int>(type: "integer", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                SentAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                CompletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_GoodsReceipts", x => x.Id);
                table.ForeignKey(
                    name: "FK_GoodsReceipts_Companies_CompanyId",
                    column: x => x.CompanyId,
                    principalTable: "Companies",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_GoodsReceipts_Suppliers_SupplierId",
                    column: x => x.SupplierId,
                    principalTable: "Suppliers",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_GoodsReceipts_Users_CreatedByUserId",
                    column: x => x.CreatedByUserId,
                    principalTable: "Users",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateTable(
            name: "GoodsReceiptDecisions",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                ReceiptId = table.Column<int>(type: "integer", nullable: false),
                Round = table.Column<int>(type: "integer", nullable: false),
                ProductId = table.Column<int>(type: "integer", nullable: true),
                Code = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                Action = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                Reason = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                UnitCost = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                LinkedProductId = table.Column<int>(type: "integer", nullable: true),
                UserId = table.Column<int>(type: "integer", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_GoodsReceiptDecisions", x => x.Id);
                table.ForeignKey(
                    name: "FK_GoodsReceiptDecisions_GoodsReceipts_ReceiptId",
                    column: x => x.ReceiptId,
                    principalTable: "GoodsReceipts",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_GoodsReceiptDecisions_Products_LinkedProductId",
                    column: x => x.LinkedProductId,
                    principalTable: "Products",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_GoodsReceiptDecisions_Products_ProductId",
                    column: x => x.ProductId,
                    principalTable: "Products",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_GoodsReceiptDecisions_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateTable(
            name: "GoodsReceiptEntries",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                ReceiptId = table.Column<int>(type: "integer", nullable: false),
                ProductId = table.Column<int>(type: "integer", nullable: false),
                Quantity = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                CostedQuantity = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                UnitRealCost = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                UnitNetCost = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                PreviousRealCost = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                PreviousNetCost = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_GoodsReceiptEntries", x => x.Id);
                table.ForeignKey(
                    name: "FK_GoodsReceiptEntries_GoodsReceipts_ReceiptId",
                    column: x => x.ReceiptId,
                    principalTable: "GoodsReceipts",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_GoodsReceiptEntries_Products_ProductId",
                    column: x => x.ProductId,
                    principalTable: "Products",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateTable(
            name: "GoodsReceiptEvents",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                ReceiptId = table.Column<int>(type: "integer", nullable: false),
                Type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                UserId = table.Column<int>(type: "integer", nullable: false),
                Detail = table.Column<string>(type: "character varying(600)", maxLength: 600, nullable: true),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_GoodsReceiptEvents", x => x.Id);
                table.ForeignKey(
                    name: "FK_GoodsReceiptEvents_GoodsReceipts_ReceiptId",
                    column: x => x.ReceiptId,
                    principalTable: "GoodsReceipts",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_GoodsReceiptEvents_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateTable(
            name: "GoodsReceiptItems",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                ReceiptId = table.Column<int>(type: "integer", nullable: false),
                Position = table.Column<int>(type: "integer", nullable: false),
                ProductId = table.Column<int>(type: "integer", nullable: false),
                PackagingId = table.Column<int>(type: "integer", nullable: true),
                PackagingName = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                PackageUnits = table.Column<int>(type: "integer", nullable: false),
                Quantity = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                UnitPrice = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false),
                Note = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_GoodsReceiptItems", x => x.Id);
                table.ForeignKey(
                    name: "FK_GoodsReceiptItems_GoodsReceipts_ReceiptId",
                    column: x => x.ReceiptId,
                    principalTable: "GoodsReceipts",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_GoodsReceiptItems_Products_ProductId",
                    column: x => x.ProductId,
                    principalTable: "Products",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateTable(
            name: "GoodsReceiptReads",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                ReceiptId = table.Column<int>(type: "integer", nullable: false),
                Round = table.Column<int>(type: "integer", nullable: false),
                ProductId = table.Column<int>(type: "integer", nullable: true),
                Code = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                PackagingName = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                PackageUnits = table.Column<int>(type: "integer", nullable: false),
                Units = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                Damaged = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                Note = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                UserId = table.Column<int>(type: "integer", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_GoodsReceiptReads", x => x.Id);
                table.ForeignKey(
                    name: "FK_GoodsReceiptReads_GoodsReceipts_ReceiptId",
                    column: x => x.ReceiptId,
                    principalTable: "GoodsReceipts",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_GoodsReceiptReads_Products_ProductId",
                    column: x => x.ProductId,
                    principalTable: "Products",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_GoodsReceiptReads_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateIndex(
            name: "IX_SuppliersPurchasing_ReceiptId",
            table: "SuppliersPurchasing",
            column: "ReceiptId");

        migrationBuilder.CreateIndex(
            name: "IX_GoodsReceiptDecisions_LinkedProductId",
            table: "GoodsReceiptDecisions",
            column: "LinkedProductId");

        migrationBuilder.CreateIndex(
            name: "IX_GoodsReceiptDecisions_ProductId",
            table: "GoodsReceiptDecisions",
            column: "ProductId");

        migrationBuilder.CreateIndex(
            name: "IX_GoodsReceiptDecisions_ReceiptId",
            table: "GoodsReceiptDecisions",
            column: "ReceiptId");

        migrationBuilder.CreateIndex(
            name: "IX_GoodsReceiptDecisions_UserId",
            table: "GoodsReceiptDecisions",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_GoodsReceiptEntries_ProductId",
            table: "GoodsReceiptEntries",
            column: "ProductId");

        migrationBuilder.CreateIndex(
            name: "IX_GoodsReceiptEntries_ReceiptId",
            table: "GoodsReceiptEntries",
            column: "ReceiptId");

        migrationBuilder.CreateIndex(
            name: "IX_GoodsReceiptEvents_ReceiptId",
            table: "GoodsReceiptEvents",
            column: "ReceiptId");

        migrationBuilder.CreateIndex(
            name: "IX_GoodsReceiptEvents_UserId",
            table: "GoodsReceiptEvents",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_GoodsReceiptItems_ProductId",
            table: "GoodsReceiptItems",
            column: "ProductId");

        migrationBuilder.CreateIndex(
            name: "IX_GoodsReceiptItems_ReceiptId",
            table: "GoodsReceiptItems",
            column: "ReceiptId");

        migrationBuilder.CreateIndex(
            name: "IX_GoodsReceiptReads_ProductId",
            table: "GoodsReceiptReads",
            column: "ProductId");

        migrationBuilder.CreateIndex(
            name: "IX_GoodsReceiptReads_ReceiptId_Round",
            table: "GoodsReceiptReads",
            columns: new[] { "ReceiptId", "Round" });

        migrationBuilder.CreateIndex(
            name: "IX_GoodsReceiptReads_UserId",
            table: "GoodsReceiptReads",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_GoodsReceipts_ClientId",
            table: "GoodsReceipts",
            column: "ClientId",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_GoodsReceipts_CompanyId_Status_CreatedAt",
            table: "GoodsReceipts",
            columns: new[] { "CompanyId", "Status", "CreatedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_GoodsReceipts_CreatedByUserId",
            table: "GoodsReceipts",
            column: "CreatedByUserId");

        migrationBuilder.CreateIndex(
            name: "IX_GoodsReceipts_SupplierId_Number_Series",
            table: "GoodsReceipts",
            columns: new[] { "SupplierId", "Number", "Series" },
            unique: true,
            filter: "\"Number\" <> '' AND \"Status\" NOT IN ('Canceled', 'Reversed')");

        migrationBuilder.AddForeignKey(
            name: "FK_SuppliersPurchasing_GoodsReceipts_ReceiptId",
            table: "SuppliersPurchasing",
            column: "ReceiptId",
            principalTable: "GoodsReceipts",
            principalColumn: "Id");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_SuppliersPurchasing_GoodsReceipts_ReceiptId",
            table: "SuppliersPurchasing");

        migrationBuilder.DropTable(
            name: "GoodsReceiptDecisions");

        migrationBuilder.DropTable(
            name: "GoodsReceiptEntries");

        migrationBuilder.DropTable(
            name: "GoodsReceiptEvents");

        migrationBuilder.DropTable(
            name: "GoodsReceiptItems");

        migrationBuilder.DropTable(
            name: "GoodsReceiptReads");

        migrationBuilder.DropTable(
            name: "GoodsReceipts");

        migrationBuilder.DropIndex(
            name: "IX_SuppliersPurchasing_ReceiptId",
            table: "SuppliersPurchasing");

        migrationBuilder.DropColumn(
            name: "CheckGoods",
            table: "SystemOptions");

        migrationBuilder.DropColumn(
            name: "Amount",
            table: "SuppliersPurchasing");

        migrationBuilder.DropColumn(
            name: "ReceiptId",
            table: "SuppliersPurchasing");

        migrationBuilder.AlterColumn<decimal>(
            name: "UnitPrice",
            table: "SuppliersPurchasing",
            type: "numeric(18,2)",
            precision: 18,
            scale: 2,
            nullable: false,
            oldClrType: typeof(decimal),
            oldType: "numeric(18,6)",
            oldPrecision: 18,
            oldScale: 6);
    }
}

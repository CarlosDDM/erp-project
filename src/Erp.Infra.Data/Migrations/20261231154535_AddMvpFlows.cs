using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Erp.Infra.Data.Migrations;

/// <inheritdoc />
public partial class AddMvpFlows : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_OrderItems_OrderId",
            table: "OrderItems");

        migrationBuilder.AddColumn<bool>(
            name: "IsDisabled",
            table: "Users",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<decimal>(
            name: "Quantity",
            table: "SuppliersPurchasing",
            type: "numeric(18,3)",
            precision: 18,
            scale: 3,
            nullable: false,
            defaultValue: 0m);

        migrationBuilder.AddColumn<int>(
            name: "UserId",
            table: "SuppliersPurchasing",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<bool>(
            name: "IsDisabled",
            table: "Suppliers",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<uint>(
            name: "xmin",
            table: "StockTransfers",
            type: "xid",
            rowVersion: true,
            nullable: false,
            defaultValue: 0u);

        migrationBuilder.AddColumn<uint>(
            name: "xmin",
            table: "Stocks",
            type: "xid",
            rowVersion: true,
            nullable: false,
            defaultValue: 0u);

        migrationBuilder.AddColumn<int>(
            name: "PurchasingId",
            table: "StockMovements",
            type: "integer",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "CancelReason",
            table: "Orders",
            type: "character varying(500)",
            maxLength: 500,
            nullable: true);

        migrationBuilder.AddColumn<DateTime>(
            name: "CanceledAt",
            table: "Orders",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<DateTime>(
            name: "PaidAt",
            table: "Orders",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<uint>(
            name: "xmin",
            table: "Orders",
            type: "xid",
            rowVersion: true,
            nullable: false,
            defaultValue: 0u);

        migrationBuilder.AddColumn<decimal>(
            name: "ReceivedAmount",
            table: "OrderPayments",
            type: "numeric(18,2)",
            precision: 18,
            scale: 2,
            nullable: false,
            defaultValue: 0m);

        migrationBuilder.AddColumn<int>(
            name: "UserId",
            table: "Devolutions",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<uint>(
            name: "xmin",
            table: "Devolutions",
            type: "xid",
            rowVersion: true,
            nullable: false,
            defaultValue: 0u);

        migrationBuilder.AddColumn<decimal>(
            name: "RefundAmount",
            table: "DevolutionItems",
            type: "numeric(18,2)",
            precision: 18,
            scale: 2,
            nullable: false,
            defaultValue: 0m);

        migrationBuilder.AddColumn<bool>(
            name: "ReturnToStock",
            table: "DevolutionItems",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        // Registros anteriores: pagamento sem troco, data de pagamento e autor da devolução deduzidos do pedido.
        // Compras antigas não têm autor nem quantidade: se existirem, a criação da FK falha e nada é aplicado.
        migrationBuilder.Sql("""
            UPDATE "OrderPayments" SET "ReceivedAmount" = "Amount";
            """);

        migrationBuilder.Sql("""
            UPDATE "Orders" SET "PaidAt" = "CreatedAt" WHERE "Status" = 'Approved';
            """);

        migrationBuilder.Sql("""
            UPDATE "Devolutions" d SET "UserId" = o."UserId" FROM "Orders" o WHERE o."Id" = d."OrderId";
            """);

        migrationBuilder.CreateIndex(
            name: "IX_SuppliersPurchasing_UserId",
            table: "SuppliersPurchasing",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_StockMovements_PurchasingId",
            table: "StockMovements",
            column: "PurchasingId");

        migrationBuilder.CreateIndex(
            name: "IX_Roles_Type",
            table: "Roles",
            column: "Type",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_OrderItems_OrderId_ProductId",
            table: "OrderItems",
            columns: new[] { "OrderId", "ProductId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Devolutions_UserId",
            table: "Devolutions",
            column: "UserId");

        migrationBuilder.AddForeignKey(
            name: "FK_Devolutions_Users_UserId",
            table: "Devolutions",
            column: "UserId",
            principalTable: "Users",
            principalColumn: "Id");

        migrationBuilder.AddForeignKey(
            name: "FK_StockMovements_SuppliersPurchasing_PurchasingId",
            table: "StockMovements",
            column: "PurchasingId",
            principalTable: "SuppliersPurchasing",
            principalColumn: "Id");

        migrationBuilder.AddForeignKey(
            name: "FK_SuppliersPurchasing_Users_UserId",
            table: "SuppliersPurchasing",
            column: "UserId",
            principalTable: "Users",
            principalColumn: "Id");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Devolutions_Users_UserId",
            table: "Devolutions");

        migrationBuilder.DropForeignKey(
            name: "FK_StockMovements_SuppliersPurchasing_PurchasingId",
            table: "StockMovements");

        migrationBuilder.DropForeignKey(
            name: "FK_SuppliersPurchasing_Users_UserId",
            table: "SuppliersPurchasing");

        migrationBuilder.DropIndex(
            name: "IX_SuppliersPurchasing_UserId",
            table: "SuppliersPurchasing");

        migrationBuilder.DropIndex(
            name: "IX_StockMovements_PurchasingId",
            table: "StockMovements");

        migrationBuilder.DropIndex(
            name: "IX_Roles_Type",
            table: "Roles");

        migrationBuilder.DropIndex(
            name: "IX_OrderItems_OrderId_ProductId",
            table: "OrderItems");

        migrationBuilder.DropIndex(
            name: "IX_Devolutions_UserId",
            table: "Devolutions");

        migrationBuilder.DropColumn(
            name: "IsDisabled",
            table: "Users");

        migrationBuilder.DropColumn(
            name: "Quantity",
            table: "SuppliersPurchasing");

        migrationBuilder.DropColumn(
            name: "UserId",
            table: "SuppliersPurchasing");

        migrationBuilder.DropColumn(
            name: "IsDisabled",
            table: "Suppliers");

        migrationBuilder.DropColumn(
            name: "xmin",
            table: "StockTransfers");

        migrationBuilder.DropColumn(
            name: "xmin",
            table: "Stocks");

        migrationBuilder.DropColumn(
            name: "PurchasingId",
            table: "StockMovements");

        migrationBuilder.DropColumn(
            name: "CancelReason",
            table: "Orders");

        migrationBuilder.DropColumn(
            name: "CanceledAt",
            table: "Orders");

        migrationBuilder.DropColumn(
            name: "PaidAt",
            table: "Orders");

        migrationBuilder.DropColumn(
            name: "xmin",
            table: "Orders");

        migrationBuilder.DropColumn(
            name: "ReceivedAmount",
            table: "OrderPayments");

        migrationBuilder.DropColumn(
            name: "UserId",
            table: "Devolutions");

        migrationBuilder.DropColumn(
            name: "xmin",
            table: "Devolutions");

        migrationBuilder.DropColumn(
            name: "RefundAmount",
            table: "DevolutionItems");

        migrationBuilder.DropColumn(
            name: "ReturnToStock",
            table: "DevolutionItems");

        migrationBuilder.CreateIndex(
            name: "IX_OrderItems_OrderId",
            table: "OrderItems",
            column: "OrderId");
    }
}

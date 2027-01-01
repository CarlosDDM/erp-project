using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Erp.Infra.Data.Migrations;

/// <inheritdoc />
public partial class AddOrderOrigin : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "ChannelId",
            table: "Orders",
            type: "integer",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "InboundOrderId",
            table: "Orders",
            type: "integer",
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_Orders_ChannelId",
            table: "Orders",
            column: "ChannelId");

        migrationBuilder.CreateIndex(
            name: "IX_Orders_InboundOrderId",
            table: "Orders",
            column: "InboundOrderId",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Orders_ChannelId",
            table: "Orders");

        migrationBuilder.DropIndex(
            name: "IX_Orders_InboundOrderId",
            table: "Orders");

        migrationBuilder.DropColumn(
            name: "ChannelId",
            table: "Orders");

        migrationBuilder.DropColumn(
            name: "InboundOrderId",
            table: "Orders");
    }
}

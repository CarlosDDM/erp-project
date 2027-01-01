using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Erp.Infra.Data.Migrations;

/// <inheritdoc />
public partial class AddIntegrations : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "SalesChannels",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                Name = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                Type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                CompanyId = table.Column<int>(type: "integer", nullable: false),
                UserId = table.Column<int>(type: "integer", nullable: false),
                IsDisabled = table.Column<bool>(type: "boolean", nullable: false),
                PublicId = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                ApiKeyHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                ApiKeyHint = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: false),
                ProtectedWebhookSecret = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_SalesChannels", x => x.Id);
                table.ForeignKey(
                    name: "FK_SalesChannels_Companies_CompanyId",
                    column: x => x.CompanyId,
                    principalTable: "Companies",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_SalesChannels_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateTable(
            name: "InboundOrders",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                ChannelId = table.Column<int>(type: "integer", nullable: false),
                ExternalNumber = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                Reference = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                State = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                ExternalUpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                Payload = table.Column<string>(type: "text", nullable: false),
                PayloadHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                ContentHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                SoldContentHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                BuyerName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                BuyerContact = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                BuyerAddress = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: true),
                Currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                PaymentCode = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                Total = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                Shipping = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                Fees = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                Problem = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                ChannelWarning = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                PriceApproved = table.Column<bool>(type: "boolean", nullable: false),
                NeedsReview = table.Column<bool>(type: "boolean", nullable: false),
                AttemptCount = table.Column<int>(type: "integer", nullable: false),
                NextAttemptAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                ReceivedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                ProcessedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_InboundOrders", x => x.Id);
                table.ForeignKey(
                    name: "FK_InboundOrders_SalesChannels_ChannelId",
                    column: x => x.ChannelId,
                    principalTable: "SalesChannels",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateTable(
            name: "SalesChannelPayments",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                ChannelId = table.Column<int>(type: "integer", nullable: false),
                ExternalCode = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                Method = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_SalesChannelPayments", x => x.Id);
                table.ForeignKey(
                    name: "FK_SalesChannelPayments_SalesChannels_ChannelId",
                    column: x => x.ChannelId,
                    principalTable: "SalesChannels",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "InboundOrderAttempts",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                InboundOrderId = table.Column<int>(type: "integer", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                Result = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                Code = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                Detail = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_InboundOrderAttempts", x => x.Id);
                table.ForeignKey(
                    name: "FK_InboundOrderAttempts_InboundOrders_InboundOrderId",
                    column: x => x.InboundOrderId,
                    principalTable: "InboundOrders",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "InboundOrderIssues",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                InboundOrderId = table.Column<int>(type: "integer", nullable: false),
                Code = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                Message = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                Line = table.Column<int>(type: "integer", nullable: true),
                ProductId = table.Column<int>(type: "integer", nullable: true),
                IsWarning = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_InboundOrderIssues", x => x.Id);
                table.ForeignKey(
                    name: "FK_InboundOrderIssues_InboundOrders_InboundOrderId",
                    column: x => x.InboundOrderId,
                    principalTable: "InboundOrders",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "InboundOrderItems",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                InboundOrderId = table.Column<int>(type: "integer", nullable: false),
                Line = table.Column<int>(type: "integer", nullable: false),
                ExternalCode = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                RequestedProductId = table.Column<int>(type: "integer", nullable: true),
                Sku = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                Barcode = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                Quantity = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                UnitPrice = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                Discount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                ProductId = table.Column<int>(type: "integer", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_InboundOrderItems", x => x.Id);
                table.ForeignKey(
                    name: "FK_InboundOrderItems_InboundOrders_InboundOrderId",
                    column: x => x.InboundOrderId,
                    principalTable: "InboundOrders",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_InboundOrderAttempts_InboundOrderId",
            table: "InboundOrderAttempts",
            column: "InboundOrderId");

        migrationBuilder.CreateIndex(
            name: "IX_InboundOrderIssues_InboundOrderId",
            table: "InboundOrderIssues",
            column: "InboundOrderId");

        migrationBuilder.CreateIndex(
            name: "IX_InboundOrderItems_InboundOrderId",
            table: "InboundOrderItems",
            column: "InboundOrderId");

        migrationBuilder.CreateIndex(
            name: "IX_InboundOrders_ChannelId_ExternalNumber",
            table: "InboundOrders",
            columns: new[] { "ChannelId", "ExternalNumber" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_InboundOrders_NeedsReview",
            table: "InboundOrders",
            column: "NeedsReview",
            filter: "\"NeedsReview\"");

        migrationBuilder.CreateIndex(
            name: "IX_InboundOrders_ReceivedAt",
            table: "InboundOrders",
            column: "ReceivedAt");

        migrationBuilder.CreateIndex(
            name: "IX_InboundOrders_Status_NextAttemptAt",
            table: "InboundOrders",
            columns: new[] { "Status", "NextAttemptAt" });

        migrationBuilder.CreateIndex(
            name: "IX_SalesChannelPayments_ChannelId_ExternalCode",
            table: "SalesChannelPayments",
            columns: new[] { "ChannelId", "ExternalCode" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_SalesChannels_CompanyId",
            table: "SalesChannels",
            column: "CompanyId");

        migrationBuilder.CreateIndex(
            name: "IX_SalesChannels_Name",
            table: "SalesChannels",
            column: "Name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_SalesChannels_PublicId",
            table: "SalesChannels",
            column: "PublicId",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_SalesChannels_UserId",
            table: "SalesChannels",
            column: "UserId");

        migrationBuilder.AddForeignKey(
            name: "FK_Orders_InboundOrders_InboundOrderId",
            table: "Orders",
            column: "InboundOrderId",
            principalTable: "InboundOrders",
            principalColumn: "Id");

        migrationBuilder.AddForeignKey(
            name: "FK_Orders_SalesChannels_ChannelId",
            table: "Orders",
            column: "ChannelId",
            principalTable: "SalesChannels",
            principalColumn: "Id");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Orders_InboundOrders_InboundOrderId",
            table: "Orders");

        migrationBuilder.DropForeignKey(
            name: "FK_Orders_SalesChannels_ChannelId",
            table: "Orders");

        migrationBuilder.DropTable(
            name: "InboundOrderAttempts");

        migrationBuilder.DropTable(
            name: "InboundOrderIssues");

        migrationBuilder.DropTable(
            name: "InboundOrderItems");

        migrationBuilder.DropTable(
            name: "SalesChannelPayments");

        migrationBuilder.DropTable(
            name: "InboundOrders");

        migrationBuilder.DropTable(
            name: "SalesChannels");
    }
}

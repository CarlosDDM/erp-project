using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Erp.Infra.Data.Migrations;

/// <inheritdoc />
public partial class AddCashRegister : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "CashSessionId",
            table: "Orders",
            type: "integer",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "CashSessions",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                CompanyId = table.Column<int>(type: "integer", nullable: false),
                UserId = table.Column<int>(type: "integer", nullable: false),
                OpeningAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                OpenedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                ClosedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                ClosedByUserId = table.Column<int>(type: "integer", nullable: true),
                ClosingNote = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CashSessions", x => x.Id);
                table.ForeignKey(
                    name: "FK_CashSessions_Companies_CompanyId",
                    column: x => x.CompanyId,
                    principalTable: "Companies",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_CashSessions_Users_ClosedByUserId",
                    column: x => x.ClosedByUserId,
                    principalTable: "Users",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_CashSessions_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateTable(
            name: "CashClosings",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                CashSessionId = table.Column<int>(type: "integer", nullable: false),
                PaymentMethod = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                Expected = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                Counted = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CashClosings", x => x.Id);
                table.ForeignKey(
                    name: "FK_CashClosings_CashSessions_CashSessionId",
                    column: x => x.CashSessionId,
                    principalTable: "CashSessions",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateTable(
            name: "CashMovements",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                CashSessionId = table.Column<int>(type: "integer", nullable: false),
                UserId = table.Column<int>(type: "integer", nullable: false),
                Type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                PaymentMethod = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                Amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                OrderId = table.Column<int>(type: "integer", nullable: true),
                DevolutionId = table.Column<int>(type: "integer", nullable: true),
                Reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CashMovements", x => x.Id);
                table.ForeignKey(
                    name: "FK_CashMovements_CashSessions_CashSessionId",
                    column: x => x.CashSessionId,
                    principalTable: "CashSessions",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_CashMovements_Devolutions_DevolutionId",
                    column: x => x.DevolutionId,
                    principalTable: "Devolutions",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_CashMovements_Orders_OrderId",
                    column: x => x.OrderId,
                    principalTable: "Orders",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_CashMovements_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateIndex(
            name: "IX_Orders_CashSessionId",
            table: "Orders",
            column: "CashSessionId");

        migrationBuilder.CreateIndex(
            name: "IX_CashClosings_CashSessionId_PaymentMethod",
            table: "CashClosings",
            columns: new[] { "CashSessionId", "PaymentMethod" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_CashMovements_CashSessionId",
            table: "CashMovements",
            column: "CashSessionId");

        migrationBuilder.CreateIndex(
            name: "IX_CashMovements_DevolutionId",
            table: "CashMovements",
            column: "DevolutionId");

        migrationBuilder.CreateIndex(
            name: "IX_CashMovements_OrderId",
            table: "CashMovements",
            column: "OrderId");

        migrationBuilder.CreateIndex(
            name: "IX_CashMovements_UserId",
            table: "CashMovements",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_CashSessions_ClosedByUserId",
            table: "CashSessions",
            column: "ClosedByUserId");

        migrationBuilder.CreateIndex(
            name: "IX_CashSessions_CompanyId_OpenedAt",
            table: "CashSessions",
            columns: new[] { "CompanyId", "OpenedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_CashSessions_UserId",
            table: "CashSessions",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_CashSessions_UserId_Open",
            table: "CashSessions",
            column: "UserId",
            unique: true,
            filter: "\"Status\" = 'Open'");

        migrationBuilder.AddForeignKey(
            name: "FK_Orders_CashSessions_CashSessionId",
            table: "Orders",
            column: "CashSessionId",
            principalTable: "CashSessions",
            principalColumn: "Id");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Orders_CashSessions_CashSessionId",
            table: "Orders");

        migrationBuilder.DropTable(
            name: "CashClosings");

        migrationBuilder.DropTable(
            name: "CashMovements");

        migrationBuilder.DropTable(
            name: "CashSessions");

        migrationBuilder.DropIndex(
            name: "IX_Orders_CashSessionId",
            table: "Orders");

        migrationBuilder.DropColumn(
            name: "CashSessionId",
            table: "Orders");
    }
}

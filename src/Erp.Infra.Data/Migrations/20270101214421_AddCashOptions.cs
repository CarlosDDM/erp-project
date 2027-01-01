using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Erp.Infra.Data.Migrations;

/// <inheritdoc />
public partial class AddCashOptions : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // Os caixas que já existem foram abertos e fechados com contagem: daí o padrão verdadeiro nas colunas novas.
        migrationBuilder.AddColumn<bool>(
            name: "CountsOnClose",
            table: "CashSessions",
            type: "boolean",
            nullable: false,
            defaultValue: true);

        migrationBuilder.AddColumn<bool>(
            name: "OpeningKnown",
            table: "CashSessions",
            type: "boolean",
            nullable: false,
            defaultValue: true);

        migrationBuilder.AlterColumn<decimal>(
            name: "Expected",
            table: "CashClosings",
            type: "numeric(18,2)",
            precision: 18,
            scale: 2,
            nullable: true,
            oldClrType: typeof(decimal),
            oldType: "numeric(18,2)",
            oldPrecision: 18,
            oldScale: 2);

        migrationBuilder.AlterColumn<decimal>(
            name: "Counted",
            table: "CashClosings",
            type: "numeric(18,2)",
            precision: 18,
            scale: 2,
            nullable: true,
            oldClrType: typeof(decimal),
            oldType: "numeric(18,2)",
            oldPrecision: 18,
            oldScale: 2);

        migrationBuilder.CreateTable(
            name: "SystemOptions",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                CompanyId = table.Column<int>(type: "integer", nullable: true),
                IsGeneral = table.Column<bool>(type: "boolean", nullable: false),
                AskOpeningCash = table.Column<bool>(type: "boolean", nullable: true),
                CountCashOnClose = table.Column<bool>(type: "boolean", nullable: true),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_SystemOptions", x => x.Id);
                table.ForeignKey(
                    name: "FK_SystemOptions_Companies_CompanyId",
                    column: x => x.CompanyId,
                    principalTable: "Companies",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateIndex(
            name: "IX_SystemOptions_CompanyId",
            table: "SystemOptions",
            column: "CompanyId",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_SystemOptions_General",
            table: "SystemOptions",
            column: "IsGeneral",
            unique: true,
            filter: "\"IsGeneral\"");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "SystemOptions");

        migrationBuilder.DropColumn(
            name: "CountsOnClose",
            table: "CashSessions");

        migrationBuilder.DropColumn(
            name: "OpeningKnown",
            table: "CashSessions");

        migrationBuilder.AlterColumn<decimal>(
            name: "Expected",
            table: "CashClosings",
            type: "numeric(18,2)",
            precision: 18,
            scale: 2,
            nullable: false,
            defaultValue: 0m,
            oldClrType: typeof(decimal),
            oldType: "numeric(18,2)",
            oldPrecision: 18,
            oldScale: 2,
            oldNullable: true);

        migrationBuilder.AlterColumn<decimal>(
            name: "Counted",
            table: "CashClosings",
            type: "numeric(18,2)",
            precision: 18,
            scale: 2,
            nullable: false,
            defaultValue: 0m,
            oldClrType: typeof(decimal),
            oldType: "numeric(18,2)",
            oldPrecision: 18,
            oldScale: 2,
            oldNullable: true);
    }
}

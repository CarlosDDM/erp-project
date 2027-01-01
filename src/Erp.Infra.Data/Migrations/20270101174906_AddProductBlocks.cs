using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Erp.Infra.Data.Migrations;

/// <inheritdoc />
public partial class AddProductBlocks : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ProductBlocks",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                ProductId = table.Column<int>(type: "integer", nullable: false),
                CompanyId = table.Column<int>(type: "integer", nullable: true),
                Type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                Reason = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                UserId = table.Column<int>(type: "integer", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ProductBlocks", x => x.Id);
                table.ForeignKey(
                    name: "FK_ProductBlocks_Companies_CompanyId",
                    column: x => x.CompanyId,
                    principalTable: "Companies",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_ProductBlocks_Products_ProductId",
                    column: x => x.ProductId,
                    principalTable: "Products",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_ProductBlocks_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateIndex(
            name: "IX_ProductBlocks_CompanyId",
            table: "ProductBlocks",
            column: "CompanyId");

        migrationBuilder.CreateIndex(
            name: "IX_ProductBlocks_ProductId_Type",
            table: "ProductBlocks",
            columns: new[] { "ProductId", "Type" },
            unique: true,
            filter: "\"CompanyId\" IS NULL");

        migrationBuilder.CreateIndex(
            name: "IX_ProductBlocks_ProductId_Type_CompanyId",
            table: "ProductBlocks",
            columns: new[] { "ProductId", "Type", "CompanyId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_ProductBlocks_UserId",
            table: "ProductBlocks",
            column: "UserId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ProductBlocks");
    }
}

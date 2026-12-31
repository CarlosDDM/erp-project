using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Erp.Infra.Data.Migrations;

/// <inheritdoc />
public partial class AddMultiCompanyOperations : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Users_Companies_CompanyId",
            table: "Users");

        migrationBuilder.DropForeignKey(
            name: "FK_Users_Roles_RoleId",
            table: "Users");

        migrationBuilder.DropIndex(
            name: "IX_Users_CompanyId",
            table: "Users");

        migrationBuilder.DropIndex(
            name: "IX_Users_Name_RoleId",
            table: "Users");

        migrationBuilder.DropIndex(
            name: "IX_Users_RoleId",
            table: "Users");

        migrationBuilder.AddColumn<string>(
            name: "Login",
            table: "Users",
            type: "character varying(60)",
            maxLength: 60,
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<int>(
            name: "CompanyId",
            table: "SuppliersPurchasing",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AlterColumn<decimal>(
            name: "Quantity",
            table: "Stocks",
            type: "numeric(18,3)",
            precision: 18,
            scale: 3,
            nullable: false,
            oldClrType: typeof(int),
            oldType: "integer");

        migrationBuilder.AddColumn<int>(
            name: "CompanyId",
            table: "Orders",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AlterColumn<decimal>(
            name: "Quantity",
            table: "OrderItems",
            type: "numeric(18,3)",
            precision: 18,
            scale: 3,
            nullable: false,
            oldClrType: typeof(int),
            oldType: "integer");

        migrationBuilder.AddColumn<int>(
            name: "CompanyId",
            table: "Devolutions",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AlterColumn<decimal>(
            name: "Quantity",
            table: "DevolutionItems",
            type: "numeric(18,3)",
            precision: 18,
            scale: 3,
            nullable: false,
            oldClrType: typeof(int),
            oldType: "integer");

        migrationBuilder.AddColumn<string>(
            name: "Address_City",
            table: "Companies",
            type: "character varying(100)",
            maxLength: 100,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "Address_CityIbgeCode",
            table: "Companies",
            type: "character varying(7)",
            maxLength: 7,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "Address_Complement",
            table: "Companies",
            type: "character varying(100)",
            maxLength: 100,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "Address_District",
            table: "Companies",
            type: "character varying(100)",
            maxLength: 100,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "Address_Number",
            table: "Companies",
            type: "character varying(20)",
            maxLength: 20,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "Address_State",
            table: "Companies",
            type: "character varying(2)",
            maxLength: 2,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "Address_Street",
            table: "Companies",
            type: "character varying(150)",
            maxLength: 150,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "Address_ZipCode",
            table: "Companies",
            type: "character varying(8)",
            maxLength: 8,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "LegalName",
            table: "Companies",
            type: "character varying(150)",
            maxLength: 150,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "StateRegistration",
            table: "Companies",
            type: "character varying(14)",
            maxLength: 14,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "TaxRegime",
            table: "Companies",
            type: "character varying(40)",
            maxLength: 40,
            nullable: true);

        migrationBuilder.CreateTable(
            name: "StockTransfers",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                FromCompanyId = table.Column<int>(type: "integer", nullable: false),
                ToCompanyId = table.Column<int>(type: "integer", nullable: false),
                UserId = table.Column<int>(type: "integer", nullable: false),
                Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_StockTransfers", x => x.Id);
                table.ForeignKey(
                    name: "FK_StockTransfers_Companies_FromCompanyId",
                    column: x => x.FromCompanyId,
                    principalTable: "Companies",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_StockTransfers_Companies_ToCompanyId",
                    column: x => x.ToCompanyId,
                    principalTable: "Companies",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_StockTransfers_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateTable(
            name: "UserCompanies",
            columns: table => new
            {
                UserId = table.Column<int>(type: "integer", nullable: false),
                CompanyId = table.Column<int>(type: "integer", nullable: false),
                RoleId = table.Column<int>(type: "integer", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_UserCompanies", x => new { x.UserId, x.CompanyId });
                table.ForeignKey(
                    name: "FK_UserCompanies_Companies_CompanyId",
                    column: x => x.CompanyId,
                    principalTable: "Companies",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_UserCompanies_Roles_RoleId",
                    column: x => x.RoleId,
                    principalTable: "Roles",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_UserCompanies_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id");
            });

        // Preserva os dados existentes antes de remover Users.CompanyId e Users.RoleId.
        migrationBuilder.Sql("""
            INSERT INTO "UserCompanies" ("UserId", "CompanyId", "RoleId", "CreatedAt")
            SELECT "Id", "CompanyId", "RoleId", "CreatedAt" FROM "Users";
            """);

        // Login provisório e único para usuários que já existiam.
        migrationBuilder.Sql("""
            UPDATE "Users" SET "Login" = 'usuario' || "Id";
            """);

        migrationBuilder.Sql("""
            UPDATE "Orders" o SET "CompanyId" = u."CompanyId" FROM "Users" u WHERE u."Id" = o."UserId";
            """);

        migrationBuilder.Sql("""
            UPDATE "Devolutions" d SET "CompanyId" = o."CompanyId" FROM "Orders" o WHERE o."Id" = d."OrderId";
            """);

        // Compras antigas não indicam a empresa: só dá para deduzir quando existe uma única.
        // Com várias empresas e compras já gravadas, a criação da FK falha e nada é aplicado.
        migrationBuilder.Sql("""
            UPDATE "SuppliersPurchasing" SET "CompanyId" = (SELECT MIN("Id") FROM "Companies")
            WHERE (SELECT COUNT(*) FROM "Companies") = 1;
            """);

        migrationBuilder.DropColumn(
            name: "CompanyId",
            table: "Users");

        migrationBuilder.DropColumn(
            name: "RoleId",
            table: "Users");

        migrationBuilder.CreateTable(
            name: "StockMovements",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                CompanyId = table.Column<int>(type: "integer", nullable: false),
                ProductId = table.Column<int>(type: "integer", nullable: false),
                UserId = table.Column<int>(type: "integer", nullable: false),
                Type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                Quantity = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                OrderId = table.Column<int>(type: "integer", nullable: true),
                DevolutionId = table.Column<int>(type: "integer", nullable: true),
                TransferId = table.Column<int>(type: "integer", nullable: true),
                Reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_StockMovements", x => x.Id);
                table.ForeignKey(
                    name: "FK_StockMovements_Companies_CompanyId",
                    column: x => x.CompanyId,
                    principalTable: "Companies",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_StockMovements_Devolutions_DevolutionId",
                    column: x => x.DevolutionId,
                    principalTable: "Devolutions",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_StockMovements_Orders_OrderId",
                    column: x => x.OrderId,
                    principalTable: "Orders",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_StockMovements_Products_ProductId",
                    column: x => x.ProductId,
                    principalTable: "Products",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_StockMovements_StockTransfers_TransferId",
                    column: x => x.TransferId,
                    principalTable: "StockTransfers",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_StockMovements_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateTable(
            name: "StockTransferItems",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                TransferId = table.Column<int>(type: "integer", nullable: false),
                ProductId = table.Column<int>(type: "integer", nullable: false),
                Quantity = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_StockTransferItems", x => x.Id);
                table.ForeignKey(
                    name: "FK_StockTransferItems_Products_ProductId",
                    column: x => x.ProductId,
                    principalTable: "Products",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_StockTransferItems_StockTransfers_TransferId",
                    column: x => x.TransferId,
                    principalTable: "StockTransfers",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateIndex(
            name: "IX_Users_Login",
            table: "Users",
            column: "Login",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Users_Name",
            table: "Users",
            column: "Name");

        migrationBuilder.CreateIndex(
            name: "IX_SuppliersPurchasing_CompanyId_CreatedAt",
            table: "SuppliersPurchasing",
            columns: new[] { "CompanyId", "CreatedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_Orders_CompanyId_CreatedAt",
            table: "Orders",
            columns: new[] { "CompanyId", "CreatedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_Devolutions_CompanyId_CreatedAt",
            table: "Devolutions",
            columns: new[] { "CompanyId", "CreatedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_StockMovements_CompanyId_ProductId_CreatedAt",
            table: "StockMovements",
            columns: new[] { "CompanyId", "ProductId", "CreatedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_StockMovements_DevolutionId",
            table: "StockMovements",
            column: "DevolutionId");

        migrationBuilder.CreateIndex(
            name: "IX_StockMovements_OrderId",
            table: "StockMovements",
            column: "OrderId");

        migrationBuilder.CreateIndex(
            name: "IX_StockMovements_ProductId",
            table: "StockMovements",
            column: "ProductId");

        migrationBuilder.CreateIndex(
            name: "IX_StockMovements_TransferId",
            table: "StockMovements",
            column: "TransferId");

        migrationBuilder.CreateIndex(
            name: "IX_StockMovements_UserId",
            table: "StockMovements",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_StockTransferItems_ProductId",
            table: "StockTransferItems",
            column: "ProductId");

        migrationBuilder.CreateIndex(
            name: "IX_StockTransferItems_TransferId_ProductId",
            table: "StockTransferItems",
            columns: new[] { "TransferId", "ProductId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_StockTransfers_FromCompanyId_CreatedAt",
            table: "StockTransfers",
            columns: new[] { "FromCompanyId", "CreatedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_StockTransfers_ToCompanyId_CreatedAt",
            table: "StockTransfers",
            columns: new[] { "ToCompanyId", "CreatedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_StockTransfers_UserId",
            table: "StockTransfers",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_UserCompanies_CompanyId",
            table: "UserCompanies",
            column: "CompanyId");

        migrationBuilder.CreateIndex(
            name: "IX_UserCompanies_RoleId",
            table: "UserCompanies",
            column: "RoleId");

        migrationBuilder.AddForeignKey(
            name: "FK_Devolutions_Companies_CompanyId",
            table: "Devolutions",
            column: "CompanyId",
            principalTable: "Companies",
            principalColumn: "Id");

        migrationBuilder.AddForeignKey(
            name: "FK_Orders_Companies_CompanyId",
            table: "Orders",
            column: "CompanyId",
            principalTable: "Companies",
            principalColumn: "Id");

        migrationBuilder.AddForeignKey(
            name: "FK_SuppliersPurchasing_Companies_CompanyId",
            table: "SuppliersPurchasing",
            column: "CompanyId",
            principalTable: "Companies",
            principalColumn: "Id");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Devolutions_Companies_CompanyId",
            table: "Devolutions");

        migrationBuilder.DropForeignKey(
            name: "FK_Orders_Companies_CompanyId",
            table: "Orders");

        migrationBuilder.DropForeignKey(
            name: "FK_SuppliersPurchasing_Companies_CompanyId",
            table: "SuppliersPurchasing");

        migrationBuilder.DropTable(
            name: "StockMovements");

        migrationBuilder.DropTable(
            name: "StockTransferItems");

        migrationBuilder.AddColumn<int>(
            name: "CompanyId",
            table: "Users",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<int>(
            name: "RoleId",
            table: "Users",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        // O modelo antigo só aceita uma empresa por usuário: mantém a de menor Id.
        migrationBuilder.Sql("""
            UPDATE "Users" u SET "CompanyId" = uc."CompanyId", "RoleId" = uc."RoleId"
            FROM (SELECT DISTINCT ON ("UserId") * FROM "UserCompanies" ORDER BY "UserId", "CompanyId") uc
            WHERE uc."UserId" = u."Id";
            """);

        migrationBuilder.DropTable(
            name: "UserCompanies");

        migrationBuilder.DropTable(
            name: "StockTransfers");

        migrationBuilder.DropIndex(
            name: "IX_Users_Login",
            table: "Users");

        migrationBuilder.DropIndex(
            name: "IX_Users_Name",
            table: "Users");

        migrationBuilder.DropIndex(
            name: "IX_SuppliersPurchasing_CompanyId_CreatedAt",
            table: "SuppliersPurchasing");

        migrationBuilder.DropIndex(
            name: "IX_Orders_CompanyId_CreatedAt",
            table: "Orders");

        migrationBuilder.DropIndex(
            name: "IX_Devolutions_CompanyId_CreatedAt",
            table: "Devolutions");

        migrationBuilder.DropColumn(
            name: "Login",
            table: "Users");

        migrationBuilder.DropColumn(
            name: "CompanyId",
            table: "SuppliersPurchasing");

        migrationBuilder.DropColumn(
            name: "CompanyId",
            table: "Orders");

        migrationBuilder.DropColumn(
            name: "CompanyId",
            table: "Devolutions");

        migrationBuilder.DropColumn(
            name: "Address_City",
            table: "Companies");

        migrationBuilder.DropColumn(
            name: "Address_CityIbgeCode",
            table: "Companies");

        migrationBuilder.DropColumn(
            name: "Address_Complement",
            table: "Companies");

        migrationBuilder.DropColumn(
            name: "Address_District",
            table: "Companies");

        migrationBuilder.DropColumn(
            name: "Address_Number",
            table: "Companies");

        migrationBuilder.DropColumn(
            name: "Address_State",
            table: "Companies");

        migrationBuilder.DropColumn(
            name: "Address_Street",
            table: "Companies");

        migrationBuilder.DropColumn(
            name: "Address_ZipCode",
            table: "Companies");

        migrationBuilder.DropColumn(
            name: "LegalName",
            table: "Companies");

        migrationBuilder.DropColumn(
            name: "StateRegistration",
            table: "Companies");

        migrationBuilder.DropColumn(
            name: "TaxRegime",
            table: "Companies");

        migrationBuilder.AlterColumn<int>(
            name: "Quantity",
            table: "Stocks",
            type: "integer",
            nullable: false,
            oldClrType: typeof(decimal),
            oldType: "numeric(18,3)",
            oldPrecision: 18,
            oldScale: 3);

        migrationBuilder.AlterColumn<int>(
            name: "Quantity",
            table: "OrderItems",
            type: "integer",
            nullable: false,
            oldClrType: typeof(decimal),
            oldType: "numeric(18,3)",
            oldPrecision: 18,
            oldScale: 3);

        migrationBuilder.AlterColumn<int>(
            name: "Quantity",
            table: "DevolutionItems",
            type: "integer",
            nullable: false,
            oldClrType: typeof(decimal),
            oldType: "numeric(18,3)",
            oldPrecision: 18,
            oldScale: 3);

        migrationBuilder.CreateIndex(
            name: "IX_Users_CompanyId",
            table: "Users",
            column: "CompanyId");

        migrationBuilder.CreateIndex(
            name: "IX_Users_Name_RoleId",
            table: "Users",
            columns: new[] { "Name", "RoleId" });

        migrationBuilder.CreateIndex(
            name: "IX_Users_RoleId",
            table: "Users",
            column: "RoleId");

        migrationBuilder.AddForeignKey(
            name: "FK_Users_Companies_CompanyId",
            table: "Users",
            column: "CompanyId",
            principalTable: "Companies",
            principalColumn: "Id");

        migrationBuilder.AddForeignKey(
            name: "FK_Users_Roles_RoleId",
            table: "Users",
            column: "RoleId",
            principalTable: "Roles",
            principalColumn: "Id");
    }
}

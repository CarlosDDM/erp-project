using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Erp.Infra.Data.Migrations;

/// <inheritdoc />
public partial class AddProductPackagings : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_OrderItems_OrderId_ProductId",
            table: "OrderItems");

        migrationBuilder.AddColumn<int>(
            name: "SaleMultiple",
            table: "Products",
            type: "integer",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "PackageUnits",
            table: "OrderItems",
            type: "integer",
            nullable: false,
            defaultValue: 1);

        migrationBuilder.AddColumn<int>(
            name: "PackagingId",
            table: "OrderItems",
            type: "integer",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "PackagingName",
            table: "OrderItems",
            type: "character varying(50)",
            maxLength: 50,
            nullable: true);

        migrationBuilder.CreateTable(
            name: "ProductPackagings",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                ProductId = table.Column<int>(type: "integer", nullable: false),
                Name = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                Units = table.Column<int>(type: "integer", nullable: false),
                Barcode = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                IsActive = table.Column<bool>(type: "boolean", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ProductPackagings", x => x.Id);
                table.ForeignKey(
                    name: "FK_ProductPackagings_Products_ProductId",
                    column: x => x.ProductId,
                    principalTable: "Products",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateTable(
            name: "PackagingPrices",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                PackagingId = table.Column<int>(type: "integer", nullable: false),
                CompanyId = table.Column<int>(type: "integer", nullable: true),
                Price = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PackagingPrices", x => x.Id);
                table.ForeignKey(
                    name: "FK_PackagingPrices_Companies_CompanyId",
                    column: x => x.CompanyId,
                    principalTable: "Companies",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_PackagingPrices_ProductPackagings_PackagingId",
                    column: x => x.PackagingId,
                    principalTable: "ProductPackagings",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_OrderItems_OrderId",
            table: "OrderItems",
            column: "OrderId");

        migrationBuilder.CreateIndex(
            name: "IX_OrderItems_OrderId_ProductId",
            table: "OrderItems",
            columns: new[] { "OrderId", "ProductId" },
            unique: true,
            filter: "\"PackagingId\" IS NULL");

        migrationBuilder.CreateIndex(
            name: "IX_OrderItems_OrderId_ProductId_PackagingId",
            table: "OrderItems",
            columns: new[] { "OrderId", "ProductId", "PackagingId" },
            unique: true,
            filter: "\"PackagingId\" IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "IX_OrderItems_PackagingId",
            table: "OrderItems",
            column: "PackagingId");

        migrationBuilder.CreateIndex(
            name: "IX_PackagingPrices_CompanyId",
            table: "PackagingPrices",
            column: "CompanyId");

        migrationBuilder.CreateIndex(
            name: "IX_PackagingPrices_PackagingId_CompanyId_CreatedAt",
            table: "PackagingPrices",
            columns: new[] { "PackagingId", "CompanyId", "CreatedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_ProductPackagings_Barcode",
            table: "ProductPackagings",
            column: "Barcode");

        migrationBuilder.CreateIndex(
            name: "IX_ProductPackagings_ProductId",
            table: "ProductPackagings",
            column: "ProductId");

        migrationBuilder.AddForeignKey(
            name: "FK_OrderItems_ProductPackagings_PackagingId",
            table: "OrderItems",
            column: "PackagingId",
            principalTable: "ProductPackagings",
            principalColumn: "Id");

        migrationBuilder.Sql(BarcodeRegistry);
    }

    /// <summary>
    /// Código de barras único entre produtos e embalagens, também com dois cadastros ao mesmo tempo: os códigos em
    /// uso (de produto não excluído e das embalagens ativas dele) ficam copiados em "Barcodes", cuja chave não deixa
    /// repetir. Os gatilhos refazem as linhas do produto a cada mudança.
    /// </summary>
    private const string BarcodeRegistry = """
        CREATE TABLE "Barcodes" (
            "Code" character varying(20) NOT NULL,
            "ProductId" integer NOT NULL,
            "PackagingId" integer NULL,
            CONSTRAINT "PK_Barcodes" PRIMARY KEY ("Code")
        );
        CREATE INDEX "IX_Barcodes_ProductId" ON "Barcodes" ("ProductId");

        INSERT INTO "Barcodes" ("Code", "ProductId")
        SELECT "Barcode", "Id" FROM "Products" WHERE "Barcode" IS NOT NULL AND NOT "IsDeleted";

        CREATE FUNCTION "SyncBarcodes"(product integer) RETURNS void LANGUAGE plpgsql AS $$
        BEGIN
            -- Um cadastro de cada vez por produto.
            PERFORM 1 FROM "Products" WHERE "Id" = product FOR NO KEY UPDATE;
            DELETE FROM "Barcodes" WHERE "ProductId" = product;
            INSERT INTO "Barcodes" ("Code", "ProductId", "PackagingId")
            SELECT "Barcode", "Id", NULL FROM "Products"
                WHERE "Id" = product AND "Barcode" IS NOT NULL AND NOT "IsDeleted"
            UNION ALL
            SELECT k."Barcode", k."ProductId", k."Id" FROM "ProductPackagings" k
                JOIN "Products" p ON p."Id" = k."ProductId" AND NOT p."IsDeleted"
                WHERE k."ProductId" = product AND k."Barcode" IS NOT NULL AND k."IsActive";
        END $$;

        CREATE FUNCTION "SyncProductBarcodes"() RETURNS trigger LANGUAGE plpgsql AS $$
        BEGIN
            IF TG_OP = 'INSERT' OR OLD."Barcode" IS DISTINCT FROM NEW."Barcode" OR OLD."IsDeleted" <> NEW."IsDeleted" THEN
                PERFORM "SyncBarcodes"(NEW."Id");
            END IF;
            RETURN NULL;
        END $$;

        CREATE FUNCTION "SyncPackagingBarcodes"() RETURNS trigger LANGUAGE plpgsql AS $$
        BEGIN
            PERFORM "SyncBarcodes"(CASE WHEN TG_OP = 'DELETE' THEN OLD."ProductId" ELSE NEW."ProductId" END);
            RETURN NULL;
        END $$;

        CREATE TRIGGER "TR_Products_Barcodes" AFTER INSERT OR UPDATE ON "Products"
            FOR EACH ROW EXECUTE FUNCTION "SyncProductBarcodes"();
        CREATE TRIGGER "TR_ProductPackagings_Barcodes" AFTER INSERT OR UPDATE OR DELETE ON "ProductPackagings"
            FOR EACH ROW EXECUTE FUNCTION "SyncPackagingBarcodes"();
        """;

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            DROP TRIGGER "TR_ProductPackagings_Barcodes" ON "ProductPackagings";
            DROP TRIGGER "TR_Products_Barcodes" ON "Products";
            DROP FUNCTION "SyncPackagingBarcodes"();
            DROP FUNCTION "SyncProductBarcodes"();
            DROP FUNCTION "SyncBarcodes"(integer);
            DROP TABLE "Barcodes";
            """);

        migrationBuilder.DropForeignKey(
            name: "FK_OrderItems_ProductPackagings_PackagingId",
            table: "OrderItems");

        migrationBuilder.DropTable(
            name: "PackagingPrices");

        migrationBuilder.DropTable(
            name: "ProductPackagings");

        migrationBuilder.DropIndex(
            name: "IX_OrderItems_OrderId",
            table: "OrderItems");

        migrationBuilder.DropIndex(
            name: "IX_OrderItems_OrderId_ProductId",
            table: "OrderItems");

        migrationBuilder.DropIndex(
            name: "IX_OrderItems_OrderId_ProductId_PackagingId",
            table: "OrderItems");

        migrationBuilder.DropIndex(
            name: "IX_OrderItems_PackagingId",
            table: "OrderItems");

        migrationBuilder.DropColumn(
            name: "SaleMultiple",
            table: "Products");

        migrationBuilder.DropColumn(
            name: "PackageUnits",
            table: "OrderItems");

        migrationBuilder.DropColumn(
            name: "PackagingId",
            table: "OrderItems");

        migrationBuilder.DropColumn(
            name: "PackagingName",
            table: "OrderItems");

        migrationBuilder.CreateIndex(
            name: "IX_OrderItems_OrderId_ProductId",
            table: "OrderItems",
            columns: new[] { "OrderId", "ProductId" },
            unique: true);
    }
}

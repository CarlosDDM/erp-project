using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Erp.Infra.Data.Migrations;

/// <inheritdoc />
public partial class RenameCategoryParent : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Categories_Categories_ParentId",
            table: "Categories");

        migrationBuilder.DropIndex(
            name: "IX_Categories_Name_Department",
            table: "Categories");

        migrationBuilder.RenameColumn(
            name: "ParentId",
            table: "Categories",
            newName: "ParentCategoryId");

        migrationBuilder.RenameIndex(
            name: "IX_Categories_ParentId_Name",
            table: "Categories",
            newName: "IX_Categories_ParentCategoryId_Name");

        migrationBuilder.CreateIndex(
            name: "IX_Categories_Name",
            table: "Categories",
            column: "Name",
            unique: true,
            filter: "\"ParentCategoryId\" IS NULL");

        migrationBuilder.AddForeignKey(
            name: "FK_Categories_Categories_ParentCategoryId",
            table: "Categories",
            column: "ParentCategoryId",
            principalTable: "Categories",
            principalColumn: "Id");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Categories_Categories_ParentCategoryId",
            table: "Categories");

        migrationBuilder.DropIndex(
            name: "IX_Categories_Name",
            table: "Categories");

        migrationBuilder.RenameColumn(
            name: "ParentCategoryId",
            table: "Categories",
            newName: "ParentId");

        migrationBuilder.RenameIndex(
            name: "IX_Categories_ParentCategoryId_Name",
            table: "Categories",
            newName: "IX_Categories_ParentId_Name");

        migrationBuilder.CreateIndex(
            name: "IX_Categories_Name_Department",
            table: "Categories",
            column: "Name",
            unique: true,
            filter: "\"ParentId\" IS NULL");

        migrationBuilder.AddForeignKey(
            name: "FK_Categories_Categories_ParentId",
            table: "Categories",
            column: "ParentId",
            principalTable: "Categories",
            principalColumn: "Id");
    }
}

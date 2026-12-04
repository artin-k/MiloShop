using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MiloShop.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261204073926_ProductCardGallery : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "GalleryImages",
            table: "Products",
            type: "nvarchar(max)",
            nullable: false,
            defaultValueSql: "N'[]'");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "GalleryImages",
            table: "Products");
    }
}

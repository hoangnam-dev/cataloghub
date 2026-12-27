using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CatalogHub.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class LinkProductsToBrands : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_Products_BrandId",
                table: "Products",
                column: "BrandId");

            // EF's AddForeignKey does not express the catalog's deferrability.
            migrationBuilder.Sql("""
                ALTER TABLE "Products" ADD CONSTRAINT "FK_Products_Brands_BrandId"
                FOREIGN KEY ("BrandId") REFERENCES "Brands" ("Id")
                DEFERRABLE INITIALLY IMMEDIATE;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Products_Brands_BrandId",
                table: "Products");

            migrationBuilder.DropIndex(
                name: "IX_Products_BrandId",
                table: "Products");
        }
    }
}

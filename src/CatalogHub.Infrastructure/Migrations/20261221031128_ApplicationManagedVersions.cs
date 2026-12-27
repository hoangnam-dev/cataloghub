using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CatalogHub.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ApplicationManagedVersions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Existing brands must never match ETags issued from the 32-bit xmin system column.
            const long firstMigratedBrandVersion = 4_294_967_296L;
            migrationBuilder.AddColumn<long>(
                name: "Version",
                table: "Brands",
                type: "bigint",
                nullable: false,
                defaultValue: firstMigratedBrandVersion);

            migrationBuilder.AlterColumn<long>(
                name: "Version",
                table: "Brands",
                type: "bigint",
                nullable: false,
                defaultValue: 1L,
                oldClrType: typeof(long),
                oldType: "bigint",
                oldDefaultValue: firstMigratedBrandVersion);

            migrationBuilder.AddColumn<long>(
                name: "Version",
                table: "Products",
                type: "bigint",
                nullable: false,
                defaultValue: 1L);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Version",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "Version",
                table: "Brands");
        }
    }
}

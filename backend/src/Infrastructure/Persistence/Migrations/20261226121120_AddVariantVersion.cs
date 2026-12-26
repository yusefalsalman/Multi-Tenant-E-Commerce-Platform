using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MultiTenantCommerce.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddVariantVersion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<uint>(
                name: "xmin",
                table: "product_variants",
                type: "xid",
                rowVersion: true,
                nullable: false,
                defaultValue: 0u);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "xmin",
                table: "product_variants");
        }
    }
}

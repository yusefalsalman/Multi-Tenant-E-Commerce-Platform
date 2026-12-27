using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace MultiTenantCommerce.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddStockMovements : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "stock_movements",
                columns: table => new
                {
                    stock_movement_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    tenant_id = table.Column<int>(type: "integer", nullable: false),
                    product_variant_id = table.Column<int>(type: "integer", nullable: false),
                    quantity_change = table.Column<int>(type: "integer", nullable: false),
                    reason = table.Column<string>(type: "varchar", nullable: false),
                    changed_by = table.Column<int>(type: "integer", nullable: true),
                    occurred_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_stock_movements", x => x.stock_movement_id);
                    table.ForeignKey(
                        name: "FK_stock_movements_product_variants_tenant_id_product_variant_~",
                        columns: x => new { x.tenant_id, x.product_variant_id },
                        principalTable: "product_variants",
                        principalColumns: new[] { "tenant_id", "product_variant_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_stock_movements_tenant_id_product_variant_id",
                table: "stock_movements",
                columns: new[] { "tenant_id", "product_variant_id" });

            // Gives every existing variant a stock row, starting at 0.
            migrationBuilder.Sql("""
                INSERT INTO inventory (product_variant_id, tenant_id, quantity_on_hand, quantity_reserved, created_at)
                SELECT variant.product_variant_id, variant.tenant_id, 0, 0, CURRENT_TIMESTAMP
                FROM product_variants AS variant
                WHERE NOT EXISTS (
                    SELECT 1 FROM inventory WHERE inventory.product_variant_id = variant.product_variant_id);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "stock_movements");
        }
    }
}

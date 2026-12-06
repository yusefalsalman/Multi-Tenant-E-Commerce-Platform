using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MultiTenantCommerce.Domain.Catalog;

namespace MultiTenantCommerce.Infrastructure.Persistence;

internal sealed class InventoryConfiguration : IEntityTypeConfiguration<Inventory>
{
    public void Configure(EntityTypeBuilder<Inventory> builder)
    {
        builder.ToTable("inventory");
        builder.HasKey(stock => stock.ProductVariantId);

        builder.Property(stock => stock.ProductVariantId)
            .HasColumnName("product_variant_id")
            .ValueGeneratedNever();

        builder.Property(stock => stock.TenantId)
            .HasColumnName("tenant_id")
            .IsConcurrencyToken();

        builder.Property(stock => stock.QuantityOnHand).HasColumnName("quantity_on_hand");
        builder.Property(stock => stock.QuantityReserved).HasColumnName("quantity_reserved");

        builder.HasOne<ProductVariant>()
            .WithOne()
            .HasForeignKey<Inventory>(stock => new { stock.TenantId, stock.ProductVariantId })
            .HasPrincipalKey<ProductVariant>(variant => new { variant.TenantId, variant.Id })
            .OnDelete(DeleteBehavior.Restrict);
    }
}

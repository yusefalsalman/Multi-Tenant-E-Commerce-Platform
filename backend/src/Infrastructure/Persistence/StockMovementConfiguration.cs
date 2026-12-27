using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MultiTenantCommerce.Domain.Catalog;

namespace MultiTenantCommerce.Infrastructure.Persistence;

internal sealed class StockMovementConfiguration : IEntityTypeConfiguration<StockMovement>
{
    public void Configure(EntityTypeBuilder<StockMovement> builder)
    {
        builder.ToTable("stock_movements");
        builder.HasKey(movement => movement.Id);

        builder.Property(movement => movement.Id)
            .HasColumnName("stock_movement_id")
            .ValueGeneratedOnAdd();

        builder.Property(movement => movement.TenantId).HasColumnName("tenant_id");
        builder.Property(movement => movement.ProductVariantId).HasColumnName("product_variant_id");
        builder.Property(movement => movement.QuantityChange).HasColumnName("quantity_change");

        builder.Property(movement => movement.Reason)
            .HasColumnName("reason")
            .HasColumnType("varchar")
            .HasConversion<string>();

        // No foreign key, so the history stays even if the account is deleted.
        builder.Property(movement => movement.ChangedBy).HasColumnName("changed_by");
        builder.Property(movement => movement.OccurredAt).HasColumnName("occurred_at");

        builder.HasOne<ProductVariant>()
            .WithMany()
            .HasForeignKey(movement => new { movement.TenantId, movement.ProductVariantId })
            .HasPrincipalKey(variant => new { variant.TenantId, variant.Id })
            .OnDelete(DeleteBehavior.Restrict);
    }
}

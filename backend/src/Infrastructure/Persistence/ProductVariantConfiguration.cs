using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MultiTenantCommerce.Domain.Catalog;

namespace MultiTenantCommerce.Infrastructure.Persistence;

internal sealed class ProductVariantConfiguration : IEntityTypeConfiguration<ProductVariant>
{
    public void Configure(EntityTypeBuilder<ProductVariant> builder)
    {
        builder.ToTable("product_variants");
        builder.HasKey(variant => variant.Id);

        builder.Property(variant => variant.Id)
            .HasColumnName("product_variant_id")
            .ValueGeneratedOnAdd();

        builder.Property(variant => variant.TenantId)
            .HasColumnName("tenant_id")
            .IsConcurrencyToken();

        builder.Property(variant => variant.ProductId).HasColumnName("product_id");
        builder.Property(variant => variant.Name).HasColumnName("name").HasColumnType("varchar");
        builder.Property(variant => variant.Sku).HasColumnName("sku").HasColumnType("varchar");
        builder.Property(variant => variant.UnitPrice).HasColumnName("unit_price").HasColumnType("numeric");

        builder.Property(variant => variant.IsActive)
            .HasColumnName("is_active")
            .HasDefaultValue(true);

        builder.Property<uint>("Version")
            .HasColumnName("xmin")
            .IsRowVersion();

        builder.HasIndex(variant => new { variant.TenantId, variant.Sku }).IsUnique();
        builder.HasAlternateKey(variant => new { variant.TenantId, variant.Id });

        builder.HasOne<Product>()
            .WithMany()
            .HasForeignKey(variant => new { variant.TenantId, variant.ProductId })
            .HasPrincipalKey(product => new { product.TenantId, product.Id })
            .OnDelete(DeleteBehavior.Restrict);
    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MultiTenantCommerce.Domain.Catalog;
using MultiTenantCommerce.Domain.Tenancy;

namespace MultiTenantCommerce.Infrastructure.Persistence;

internal sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("products");
        builder.HasKey(product => product.Id);

        builder.Property(product => product.Id)
            .HasColumnName("product_id")
            .ValueGeneratedOnAdd();

        builder.Property(product => product.TenantId)
            .HasColumnName("tenant_id")
            .IsConcurrencyToken();

        builder.Property(product => product.Name)
            .HasColumnName("name")
            .HasColumnType("varchar")
            .IsRequired();

        builder.Property(product => product.Status)
            .HasColumnName("status")
            .HasColumnType("varchar")
            .HasConversion<string>()
            .HasDefaultValue(ProductStatus.Draft);

        builder.Property<uint>("Version")
            .HasColumnName("xmin")
            .IsRowVersion();

        builder.HasOne<Tenant>()
            .WithMany()
            .HasForeignKey(product => product.TenantId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasAlternateKey(product => new { product.TenantId, product.Id });
    }
}

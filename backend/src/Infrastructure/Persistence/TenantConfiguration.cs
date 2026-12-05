using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MultiTenantCommerce.Domain.Tenancy;

namespace MultiTenantCommerce.Infrastructure.Persistence;

internal sealed class TenantConfiguration : IEntityTypeConfiguration<Tenant>
{
    public void Configure(EntityTypeBuilder<Tenant> builder)
    {
        builder.ToTable("tenants");
        builder.HasKey(tenant => tenant.Id);

        builder.Property(tenant => tenant.Id)
            .HasColumnName("tenant_id")
            .ValueGeneratedOnAdd();

        builder.Property(tenant => tenant.Name)
            .HasColumnName("name")
            .HasColumnType("varchar")
            .IsRequired();

        builder.Property(tenant => tenant.Slug)
            .HasColumnName("slug")
            .HasColumnType("varchar")
            .IsRequired();

        builder.Property(tenant => tenant.CurrencyCode)
            .HasColumnName("currency_code")
            .HasColumnType("character(3)")
            .IsRequired();

        builder.Property(tenant => tenant.IsActive)
            .HasColumnName("is_active");

        builder.HasIndex(tenant => tenant.Slug).IsUnique();
    }
}

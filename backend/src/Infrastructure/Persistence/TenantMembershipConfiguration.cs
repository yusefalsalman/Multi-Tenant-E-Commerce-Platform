using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MultiTenantCommerce.Domain.Tenancy;
using MultiTenantCommerce.Infrastructure.Identity;

namespace MultiTenantCommerce.Infrastructure.Persistence;

internal sealed class TenantMembershipConfiguration : IEntityTypeConfiguration<TenantMembership>
{
    public void Configure(EntityTypeBuilder<TenantMembership> builder)
    {
        builder.ToTable("tenant_memberships");

        builder.HasKey(membership => new { membership.UserId, membership.TenantId });
        builder.Property(membership => membership.UserId).HasColumnName("user_id");
        builder.Property(membership => membership.TenantId).HasColumnName("tenant_id");

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(membership => membership.UserId);

        builder.HasOne<Tenant>()
            .WithMany()
            .HasForeignKey(membership => membership.TenantId);
    }
}

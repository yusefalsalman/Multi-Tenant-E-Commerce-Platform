using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MultiTenantCommerce.Infrastructure.Identity;

namespace MultiTenantCommerce.Infrastructure.Persistence;

internal sealed class ApplicationUserConfiguration
    : IEntityTypeConfiguration<ApplicationUser>
{
    public void Configure(EntityTypeBuilder<ApplicationUser> builder)
    {
        builder.ToTable("users");

        builder.Property(user => user.Id).HasColumnName("user_id");
        builder.Property(user => user.Email).HasColumnName("email").IsRequired();
        builder.Property(user => user.NormalizedEmail)
            .HasColumnName("normalized_email")
            .IsRequired();
        builder.Property(user => user.DisplayName).HasColumnName("display_name").IsRequired();
        builder.Property(user => user.PasswordHash).HasColumnName("password_hash");

        builder.HasIndex(user => user.NormalizedEmail).IsUnique();
    }
}

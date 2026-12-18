using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MultiTenantCommerce.Infrastructure.Auditing;

namespace MultiTenantCommerce.Infrastructure.Persistence;

internal sealed class AuditLogEntryConfiguration : IEntityTypeConfiguration<AuditLogEntry>
{
    public void Configure(EntityTypeBuilder<AuditLogEntry> builder)
    {
        builder.ToTable("audit_log");
        builder.HasKey(entry => entry.Id);

        builder.Property(entry => entry.Id).HasColumnName("audit_log_id");
        builder.Property(entry => entry.ActorUserId).HasColumnName("actor_user_id");
        builder.Property(entry => entry.Action).HasColumnName("action").HasMaxLength(50).IsRequired();
        builder.Property(entry => entry.TenantId).HasColumnName("tenant_id");
        builder.Property(entry => entry.TargetUserId).HasColumnName("target_user_id");
        builder.Property(entry => entry.OccurredAt).HasColumnName("occurred_at");

        builder.HasIndex(entry => entry.TenantId);
    }
}

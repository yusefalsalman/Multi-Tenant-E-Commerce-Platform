using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MultiTenantCommerce.Application.Accounts;
using MultiTenantCommerce.Application.Platform;
using MultiTenantCommerce.Domain.Tenancy;
using MultiTenantCommerce.Infrastructure.Auditing;
using MultiTenantCommerce.Infrastructure.Identity;
using Npgsql;

namespace MultiTenantCommerce.Infrastructure.Persistence;

public sealed class PostgresStoreAdministration(
    CommerceDbContext db,
    ILookupNormalizer normalizer,
    ICurrentUser currentUser) : IStoreAdministration
{
    public async Task<CreateStoreResult> CreateAsync(string name, string slug, string currencyCode, CancellationToken cancellationToken)
    {
        Tenant tenant;
        try
        {
            tenant = new Tenant(name, slug, currencyCode, isActive: true);
        }
        catch (ArgumentException exception)
        {
            return new CreateStoreResult(null, [exception.Message]);
        }

        // The store's ID exists only after the first save, so both saves share one transaction.
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        db.Tenants.Add(tenant);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation,
                ConstraintName: "IX_tenants_slug"
            })
        {
            return new CreateStoreResult(null, ["A store already uses this slug."]);
        }

        Audit(AuditActions.StoreCreated, tenant.Id);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new CreateStoreResult(
            new CreatedStore(tenant.Id, tenant.Name, tenant.Slug, tenant.CurrencyCode, tenant.IsActive), []);
    }

    public async Task<bool> SetActiveAsync(int tenantId, bool isActive, CancellationToken cancellationToken)
    {
        var tenant = await db.Tenants.SingleOrDefaultAsync(tenant => tenant.Id == tenantId, cancellationToken);
        if (tenant is null)
        {
            return false;
        }

        // Already in this state: nothing changes, nothing to log.
        if (tenant.IsActive == isActive)
        {
            return true;
        }

        if (isActive)
        {
            tenant.Activate();
        }
        else
        {
            tenant.Deactivate();
        }

        Audit(isActive ? AuditActions.StoreEnabled : AuditActions.StoreDisabled, tenantId);
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<AssignVendorResult> AssignVendorAsync(int tenantId, string email, CancellationToken cancellationToken)
    {
        if (!await db.Tenants.AnyAsync(tenant => tenant.Id == tenantId, cancellationToken))
        {
            return new AssignVendorResult(AssignVendorOutcome.StoreNotFound, null);
        }

        var normalizedEmail = normalizer.NormalizeEmail(email.Trim());
        var userId = await db.Users
            .Where(user => user.NormalizedEmail == normalizedEmail)
            .Select(user => (int?)user.Id)
            .SingleOrDefaultAsync(cancellationToken);

        if (userId is not int vendorId)
        {
            return new AssignVendorResult(AssignVendorOutcome.UserNotFound, null);
        }

        db.TenantMemberships.Add(new TenantMembership { UserId = vendorId, TenantId = tenantId });
        Audit(AuditActions.VendorAssigned, tenantId, vendorId);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation,
                ConstraintName: "PK_tenant_memberships"
            })
        {
            return new AssignVendorResult(AssignVendorOutcome.AlreadyAssigned, vendorId);
        }

        return new AssignVendorResult(AssignVendorOutcome.Assigned, vendorId);
    }

    public async Task<bool> RemoveVendorAsync(int tenantId, int userId, CancellationToken cancellationToken)
    {
        var membership = await db.TenantMemberships.SingleOrDefaultAsync(
            membership => membership.TenantId == tenantId && membership.UserId == userId, cancellationToken);

        if (membership is null)
        {
            return false;
        }

        db.TenantMemberships.Remove(membership);
        Audit(AuditActions.VendorRemoved, tenantId, userId);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return false; // another request removed it at the same moment
        }

        return true;
    }

    private void Audit(string action, int tenantId, int? targetUserId = null) =>
        db.AuditLog.Add(new AuditLogEntry
        {
            ActorUserId = currentUser.UserId,
            Action = action,
            TenantId = tenantId,
            TargetUserId = targetUserId,
            OccurredAt = DateTime.UtcNow
        });
}

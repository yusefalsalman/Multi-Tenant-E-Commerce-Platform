-- Grants SuperAdmin to an existing account.
-- Usage (PowerShell, from the repository root):
--   Get-Content backend/dev/grant-superadmin.sql | docker compose exec -T postgres psql -U commerce -d commerce -v email='you@example.com'

INSERT INTO "AspNetUserRoles" ("UserId", "RoleId")
SELECT u.user_id, r."Id"
FROM users u
JOIN "AspNetRoles" r ON r."NormalizedName" = 'SUPERADMIN'
WHERE u.normalized_email = upper(:'email')
ON CONFLICT DO NOTHING;

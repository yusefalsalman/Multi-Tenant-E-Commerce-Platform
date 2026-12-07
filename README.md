# Multi-Tenant E-Commerce Platform

A shared platform for independent stores. The API uses ASP.NET Core, and the storefront and management screens use React and TypeScript.

## Local setup

Use the .NET 10 SDK, Node.js 24 with npm, and Docker Desktop with the Linux engine running. Run the commands below in PowerShell from the repository root.

### 1. Start PostgreSQL and Redis

If the terminal cannot find Docker after a per-user installation on Windows, add Docker Desktop's tooling to the current session:

```powershell
$dockerBin = "$env:LOCALAPPDATA\Programs\DockerDesktop\resources\bin"
$env:Path = "$dockerBin;$env:Path"
```

If you do not already have a `.env`, copy `.env.example` to `.env` and fill in `POSTGRES_PASSWORD` with a password for local development. Git ignores `.env`.

```powershell
docker compose config --quiet
docker compose up -d
docker compose ps
docker compose exec -T postgres pg_isready -U commerce -d commerce
docker compose exec -T redis redis-cli ping
```

Both services should show as `Up`. PostgreSQL should report `accepting connections`, and Redis should return `PONG`. The services are exposed on `127.0.0.1:5432` and `127.0.0.1:6379`. PostgreSQL keeps its data in the named `postgres_data` volume.

### 2. Build and start the API

```powershell
dotnet build backend/MultiTenantCommerce.slnx
dotnet run --project backend/src/Api/MultiTenantCommerce.Api.csproj --launch-profile http
```

- [Health check](http://localhost:5254/health) should show `Healthy`. It checks that the API can respond.
- [Swagger UI](http://localhost:5254/swagger) is available in Development. After you seed a store, use `GET /api/stores/{storeSlug}` to check its public details.

### 3. Build and start the frontend

In a second PowerShell terminal at the repository root:

```powershell
npm.cmd --prefix frontend ci
npm.cmd --prefix frontend run lint
npm.cmd --prefix frontend run build
npm.cmd --prefix frontend run dev -- --host 127.0.0.1
```

Open the URL printed by Vite, usually [http://127.0.0.1:5173](http://127.0.0.1:5173). The React starter should render.

Press **Ctrl+C** in each app terminal to stop it. Run `docker compose stop` to stop PostgreSQL and Redis and retain the local data.

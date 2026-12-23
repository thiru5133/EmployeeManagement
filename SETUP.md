# Local Setup & Run Guide

Quickstart guide for anyone who just cloned **EmployeeManagement** (.NET 10 Web API + SQL Server + Redis).

---

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download) (`dotnet --version`)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) (running)
- [EF Core CLI tool](https://learn.microsoft.com/ef/core/cli/dotnet):
  ```powershell
  dotnet tool install --global dotnet-ef
  ```
- Optional: [SSMS](https://aka.ms/ssms) (to inspect SQL Server tables)

---

## 1. Clone the Repo

```powershell
git clone https://github.com/thiru5133/EmployeeManagement.git
cd EmployeeManagement
```

> Make sure you run all `dotnet` and `docker compose` commands from the **repo root** (`EmployeeManagement/`).

---

## Option A — Run the Full Stack with Docker Compose (Recommended)

This starts **SQL Server 2022 + Redis 7 + API** together.

### Step 1: Create your `.env` file

```powershell
Copy-Item .env.example .env
```

Open `.env` (already gitignored — never commit it) and set your values:

```env
ASPNETCORE_ENVIRONMENT=Development
MSSQL_SA_PASSWORD=Admin@123456
JWT_KEY=ReplaceWithASecretSigningKeyOfAtLeast32Chars!
JWT_ISSUER=EmployeeManagementAPI
JWT_AUDIENCE=EmployeeManagementClient
JWT_DURATION_MINUTES=60
```

> `JWT_KEY` **must be at least 32 characters** — startup validation (`JwtOptions`) rejects shorter/missing keys immediately.

### Step 2: Start containers

```powershell
# If you previously ran a standalone "sqlserver" container on port 1433, stop it first:
docker stop sqlserver

docker compose up --build
```

Services exposed on localhost:

| Service | Address | Notes |
|---|---|---|
| API | `http://localhost:5293` | Container port `8080` mapped to `5293` |
| Swagger UI | `http://localhost:5293/swagger` | Enabled in `Development` |
| Health (Liveness) | `http://localhost:5293/health` | Fast process check |
| Health (Readiness) | `http://localhost:5293/health/ready` | Checks SQL Server connectivity |
| SQL Server | `localhost,1433` | Login `sa` / password from `.env` |
| Redis | `localhost:6379` | Ready for distributed caching* |

*\*Note: Redis runs in Compose ready for multi-instance caching; `DepartmentService` currently uses `IMemoryCache`.*

### Step 3: Create / Update the Database Schema

In a **second terminal** inside the repo root (once SQL Server shows healthy):

```powershell
# Use your user-secrets connection string (or pass --connection directly)
dotnet ef database update --project EmployeeManagement.API --connection "Server=localhost,1433;Database=EmployeeManagementDB;User Id=sa;Password=Admin@123456;TrustServerCertificate=True;"
```

*(If you also configured `dotnet user-secrets` in Option B below, you can omit `--connection`.)*

---

## Option B — Run the API Locally with `dotnet run` (Visual Studio / CLI)

Use this when debugging with Visual Studio (**F5**) or running the API directly on Windows.

### Step 1: Start SQL Server in Docker

```powershell
docker run -e "ACCEPT_EULA=Y" -e "MSSQL_SA_PASSWORD=Admin@123456" -p 1433:1433 --name sqlserver --restart unless-stopped -d mcr.microsoft.com/mssql/server:2022-latest
```

Wait ~15 seconds for SQL Server to finish booting. *(If the container already exists, just run `docker start sqlserver`.)*

### Step 2: Configure Local Secrets (`dotnet user-secrets`)

Secrets are **not** stored in `appsettings.json`. `UserSecretsId` is already set in `EmployeeManagement.API.csproj`, so run:

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost,1433;Database=EmployeeManagementDB;User Id=sa;Password=Admin@123456;TrustServerCertificate=True;" --project EmployeeManagement.API

dotnet user-secrets set "Jwt:Key" "ReplaceWithASecretSigningKeyOfAtLeast32Chars!" --project EmployeeManagement.API

# Verify both are saved
dotnet user-secrets list --project EmployeeManagement.API
```

> `dotnet user-secrets` loads automatically only when `ASPNETCORE_ENVIRONMENT=Development` (`Properties/launchSettings.json` already sets this for `dotnet run` and Visual Studio).

### Step 3: Apply EF Core Migrations

```powershell
# Preview migrations and see which are (Pending)
dotnet ef migrations list --project EmployeeManagement.API

# Create/update EmployeeManagementDB and apply all migrations
dotnet ef database update --project EmployeeManagement.API
```

### Step 4: Run the API

```powershell
dotnet run --project EmployeeManagement.API
```

Or press **F5** in Visual Studio.

- Swagger UI: `http://localhost:5293/swagger`
- Readiness check: `http://localhost:5293/health/ready`

---

## 2. Connect via SSMS (Optional)

- **Server name:** `localhost,1433` (not `(localdb)\MSSQLLocalDB`)
- **Authentication:** `SQL Server Authentication`
- **Login:** `sa`
- **Password:** `Admin@123456` (or whatever you set in `.env`)
- **Trust server certificate:** Checked

After running `dotnet ef database update`, right-click **Databases** → **Refresh** (or press **F5**). You should see **`EmployeeManagementDB`** with:
- `dbo.Employees` (includes audit columns, `IsDeleted` soft delete, `RowVersion` concurrency token, filtered unique index on `Email`)
- `dbo.EmployeeDetails` (1-to-1 shared PK split)
- `dbo.Departments` (3 seeded rows: Engineering, Human Resources, Finance)
- `dbo.Users` (unique indexes on `Username` and `Email`)
- `dbo.__EFMigrationsHistory`

---

## 3. Quick Smoke Test (Auth & Roles)

1. Call `POST /api/auth/login` with a demo account (or register a new one via `POST /api/auth/register` — hashed with `PBKDF2-SHA256`):

| Username | Password | Role |
|---|---|---|
| `admin` | `Admin@123` | `Admin` |
| `user` | `User@123` | `User` |

2. Copy the `token` from the response → click **Authorize** in Swagger → enter `Bearer <token>`.
3. Access rules:
   - `GET` endpoints: public
   - `POST` / `PUT /api/employee`: any authenticated user (`401` without token)
   - `DELETE /api/employee/{id}` and `POST /api/department`: **`Admin` only** (`403` for `User` role)
4. Rate limits: `100 req/min` globally, `10 req/min` on `/api/auth/*` (`429 Too Many Requests`). Health probes are exempt.

---

## 4. Build, Unit Tests & Code Coverage

```powershell
# Restore & build (enforces Directory.Build.props + .editorconfig analyzers)
dotnet restore EmployeeManagement.slnx
dotnet build EmployeeManagement.slnx -c Release --no-restore

# Run all unit tests
dotnet test -c Release --no-build

# Run unit tests with Cobertura code coverage report
dotnet test -c Release --no-build --collect:"XPlat Code Coverage"
```

---

## 5. Useful EF Core & Reset Commands

```powershell
# Add a new migration after changing a Model or AppDbContext
dotnet ef migrations add <MigrationName> --project EmployeeManagement.API

# Preview SQL without modifying the database
dotnet ef migrations script --project EmployeeManagement.API

# Generate an idempotent SQL script for CI/CD / Azure SQL
dotnet ef migrations script --idempotent --project EmployeeManagement.API -o migrate.sql

# Wipe and recreate ONLY the database (keeps Docker container)
dotnet ef database drop --project EmployeeManagement.API --force
dotnet ef database update --project EmployeeManagement.API

# Full Docker Compose reset (required if you changed MSSQL_SA_PASSWORD in .env!)
docker compose down -v
docker compose up --build
```

---

## 6. Common Issues & Fixes

| Symptom | Cause & Fix |
|---|---|
| `The file 'C:\Users\...\EmployeeManagement.API' could not be found.` | You ran `dotnet ef` outside the repo root. Run `cd /d D:\Dotnet-Learning\EmployeeManagement` first (or use your clone path). |
| `Failed to bind to address http://127.0.0.1:5293: address already in use` | A previous API process is still running. Stop it with `Stop-Process -Name EmployeeManagement.API -Force`. |
| `MSB3026` / `MSB3027`: `.exe` locked by another process | Stop the running `EmployeeManagement.API` process (`Stop-Process -Name EmployeeManagement.API -Force`), or pass `--configuration Release --no-build` to `dotnet ef`. |
| `Login failed for user 'sa'. Reason: Password did not match` (Error 18456) | SQL Server only reads `MSSQL_SA_PASSWORD` on first boot of an empty volume. If you edited `.env` after starting once, run `docker compose down -v` and `docker compose up --build`. |
| `EmployeeManagementDB` not visible in SSMS | A fresh container starts empty — run `dotnet ef database update`, then press **F5** on **Databases** in SSMS. Also verify server name is `localhost,1433`. |
| `The ConnectionString property has not been initialized` | Confirm `ASPNETCORE_ENVIRONMENT=Development` and check `dotnet user-secrets list --project EmployeeManagement.API`. |
| `Jwt:Key is required` / min length error on startup | Set a `Jwt:Key` of **at least 32 characters** in `.env` (Docker) or `dotnet user-secrets` (local). |
| `CREATE UNIQUE INDEX` failed during migration | Duplicate `Email` or `Username` rows exist in `Employees`/`Users`. Clean duplicates and re-run `dotnet ef database update`. |
| `port 1433 is already allocated` | Stop the standalone container (`docker stop sqlserver`) before running `docker compose up`. |

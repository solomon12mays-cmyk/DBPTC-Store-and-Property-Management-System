# DBPTC Store and Property Management System

Full-stack Store, Workshop, Asset, Requisition, and Property Management platform for **Debre Birhan Polytechnic College (DBPTC)**.

- **Backend:** C# / ASP.NET Core Web API (`.NET 10`), Entity Framework Core + Npgsql, PostgreSQL 17, JWT Bearer Authentication, BCrypt, QuestPDF, Swashbuckle / OpenAPI, xUnit + Moq
- **Frontend:** React 19, Vite 8, role-based web portal proxying `/api/*` and `/health` to the backend

## Repository Layout

```text
DbptcSpms.sln
├── Backend/
│   ├── Controllers/                      # 25 REST controllers (/api/* + /health)
│   ├── Models/                           # Common envelopes, Entities, Enums, DTOs
│   ├── Data/                             # AppDbContext, DbInitializer, SqlScripts/
│   ├── Migrations/                       # EF Core migrations (InitialCreate)
│   ├── Services/Implementations/         # Domain, workflow, security, & PDF services
│   ├── Middleware/                       # GlobalExceptionHandler, PasswordChangeEnforcementMiddleware
│   ├── Security/                         # JwtTokenService, CurrentUserService
│   ├── Configuration/                    # PolicyOptions, JwtOptions, CorsOptions, SeedOptions
│   ├── DbptcSpms.Api.http                # Ready-to-run HTTP API workflow examples
│   ├── Dockerfile                        # Multi-stage .NET 10 production container
│   └── Program.cs
├── frontend/
│   ├── src/api/client.js                 # JWT + automatic refresh + PDF download client
│   ├── src/components/                   # LoginView, ChangePasswordView, UI primitives
│   ├── src/pages/                        # Dashboard, Admin, Store, Requisitions, Assets/Workshop, Planning/Reports
│   ├── nginx.conf                        # Production SPA + /api reverse proxy
│   ├── Dockerfile                        # Node 24 build -> Nginx 1.27 runtime
│   └── vite.config.js                    # Dev server on :5173 proxying /api and /health
├── Tests/
│   ├── DbptcSpms.Tests.csproj            # Unit, security, workflow, OpenAPI, PDF & PostgreSQL E2E tests
│   └── PostgresEndToEndTests.cs          # Isolated real PostgreSQL migration + transaction verification
├── docs/swagger-api.html                 # Self-contained offline/online Swagger OpenAPI viewer
├── docker-compose.yml                    # Full-stack Postgres + Backend + Frontend deployment
└── .env.example                          # Environment variable template for Docker Compose
```

## Institutional Roles (RBAC)

1. `STREAM` — Academic Stream Coordinator
2. `SHOP_ASSISTANT` — Shop Assistant / Workshop Custodian
3. `DEPARTMENT_HEAD` — Department Head
4. `DEAN` — Vice Dean / Dean of the College
5. `FINANCE_OFFICER` — Finance & Procurement Officer
6. `STORE_OFFICER` — Store Officer
7. `TECHNICAL_COMMITTEE` — Technical & Disposal Committee
8. `SYSTEM_ADMIN` — System Administrator (users, org structure, security policy, lock/unlock, password reset approvals, audit logs)

## Local Development Setup

### 1. Backend & PostgreSQL (`http://localhost:5207`)

1. Configure your PostgreSQL connection string (`ConnectionStrings:DefaultConnection`) and optional initial admin seed (`Seed:AdminPassword`) via environment variables, `dotnet user-secrets`, or `Backend/appsettings.json`.
2. Apply EF Core migrations:
   ```powershell
   dotnet ef database update --project Backend
   ```
3. Run the API:
   ```powershell
   dotnet run --project Backend --launch-profile http
   ```
   - Health check: `http://localhost:5207/health`
   - Live Swagger UI: `http://localhost:5207/swagger/index.html`
   - Static HTML Swagger viewer: `docs/swagger-api.html`
   - HTTP workflow examples: `Backend/DbptcSpms.Api.http`

### 2. Frontend (`http://localhost:5173`)

```powershell
cd frontend
npm install
npm run lint
npm run build
npm run dev
```

On first login as `sysadmin`, you will be prompted to change the seeded temporary password before accessing operational pages.

### 3. Automated Tests

```powershell
dotnet test DbptcSpms.sln
```

Includes `27` xUnit tests covering security policies, shelf Dean approval, Model 19/Model 22 transactions, requisition approvals, workshop & clearance flows, PDF exports, OpenAPI schema validation, and isolated real PostgreSQL E2E verification (`PostgresEndToEndTests`).

## Docker Deployment (`docker-compose.yml`)

```powershell
Copy-Item .env.example .env
# Edit .env with strong POSTGRES_PASSWORD, JWT_SECRET, and SEED_ADMIN_PASSWORD
docker compose up -d --build
```

- Web UI & `/api` reverse proxy: `http://localhost:5173`
- Direct API / Health endpoint: `http://localhost:5207/health`

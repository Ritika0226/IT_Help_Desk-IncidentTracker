# ResolveX - IT Service Desk & Incident Tracker

ResolveX is an enterprise IT service desk and incident management platform built with **ASP.NET Core (.NET 10)**, **MySQL 8.4**, **Entity Framework Core**, **ASP.NET Core Identity + JWT**, **SignalR**, **Angular (Standalone + Material)**, and **Docker**.

---

## Core Features

- **Identity, RBAC & Security Core**: 5 roles (`SuperAdmin`, `ITAdmin`, `SupportManager`, `SupportAgent`, `Employee`), strict role-creation hierarchy, email confirmation, 5-attempt lockout, rate limiting (`429 ProblemDetails`), security headers, CORS allowlist, and resource-based IDOR protection (`TicketAccessHandler`).
- **Incident Lifecycle & Optimistic Concurrency**: Race-condition-safe ticket numbering (`INC-YYYY-0001`), role-enforced state machine (`Open -> Assigned -> InProgress -> Pending -> Resolved -> Closed/Reopened`), and MySQL concurrency token checks (`409 Conflict`).
- **Intelligent Auto-Assignment**: Assigns tickets to active, available agents matching category skills with lowest active workload (tie-broken by oldest assignment timestamp), plus manual assign, agent-to-agent transfer, accept, and reject-with-reassignment.
- **SLA Engine & Automated Escalation**: Business-hours calculator (Mon–Fri `09:00–18:00`, configurable timezone & holiday exclusions), pause/resume on `Pending`, and a `BackgroundService` (`SlaMonitorService`) that triggers 80% warnings, 100% breach flags, and escalations.
- **Real-Time SignalR Notifications**: Authenticated SignalR hub (`/hubs/notifications`) pushing live notifications to server-verified `user-{userId}` groups.
- **Attachments, KB, AI Triage & Reporting**: Magic-byte validated file uploads (5 MB max, stored outside `wwwroot`), Knowledge Base with live ticket-creation suggestions & feedback, hybrid AI classification (LLM API with prompt-injection delimiters + offline keyword-rule engine fallback), ClosedXML Excel & QuestPDF PDF exports, and an append-only `AuditLog` via EF `SaveChangesInterceptor`.

---

## Architecture

```mermaid
flowchart LR
    Browser["Angular 19 SPA (Material + Chart.js + SignalR)"] --> Nginx["Nginx Reverse Proxy (:4200)"]
    Nginx -->|"/api/*"| API["ASP.NET Core Web API (.NET 10)"]
    Nginx -->|"/hubs/* (WS)"| API
    API --> App["Application Layer (DTOs, Interfaces, FluentValidation)"]
    App --> Domain["Domain Layer (Entities, Enums, Roles)"]
    API --> Infra["Infrastructure Layer (EF Core, MySQL, SignalR, SLA Worker)"]
    Infra --> MySQL[("MySQL 8.4 (Private Network)")]
    Infra --> Storage["Local Attachment Storage (/app/storage)"]
```

## Entity-Relationship Overview

```mermaid
erDiagram
    Department ||--o{ ApplicationUser : employs
    ApplicationUser ||--o{ Ticket : creates
    ApplicationUser ||--o{ Ticket : assigned_to
    ApplicationUser ||--o{ AgentSkill : has
    Category ||--o{ SubCategory : contains
    Category ||--o{ Ticket : categorizes
    Category ||--o{ AgentSkill : requires
    Ticket ||--o{ TicketComment : has
    Ticket ||--o{ TicketHistory : logs
    Ticket ||--o{ TicketAssignment : tracks
    Ticket ||--o| TicketSla : governed_by
    SlaPolicy ||--o{ TicketSla : defines
    Ticket ||--o{ Escalation : escalates
    Ticket ||--o{ Attachment : stores
    Ticket ||--o| TicketRating : rated_by
```

---

## Tech Stack

| Layer | Technology |
|---|---|
| Backend | ASP.NET Core Web API (.NET 10), C# |
| ORM & Database | Entity Framework Core 10, `MySql.EntityFrameworkCore`, MySQL 8.4 |
| Auth & Security | ASP.NET Core Identity, JWT Bearer, Resource-Based Authorization, Rate Limiting |
| Real-Time | ASP.NET Core SignalR + `@microsoft/signalr` |
| Reporting | ClosedXML (`.xlsx`), QuestPDF (`.pdf`) |
| Frontend | Angular 19 Standalone Components, Angular Material, `ng2-charts` / Chart.js |
| Logging & Tests | Serilog (Console + Rolling File), xUnit, `WebApplicationFactory` (SQLite) |
| Containers | Docker, Docker Compose, Nginx |

---

## Quick Start (Docker + MySQL)

1. Copy `.env.example` to `.env` and replace all placeholder passwords and secrets. Keep `.env` private.
2. Build and start the stack:
   ```powershell
   docker compose config
   docker compose build
   docker compose up -d
   docker compose ps
   ```
3. Open `http://localhost:4200`. The frontend proxies API and SignalR requests to the API container, which waits for MySQL's health check and applies the existing migration at startup.
4. To stop the containers without deleting local database data:
   ```powershell
   docker compose down
   ```
   Avoid `docker compose down -v` unless you intend to delete the MySQL and attachment volumes.

### Run Angular with the Vite dev server

The frontend proxy targets `http://127.0.0.1:5142`. Start the API and MySQL containers first, then run Angular separately:

```powershell
docker compose up -d --build db backend
Set-Location .\frontend
npm.cmd ci
npm.cmd start
```

The API container publishes port `5142` on localhost. If it exits during startup, check `docker compose logs backend db`; the most common cause is a missing/invalid `DB_PASSWORD` or database initialization still in progress. Do not start the Vite server without a backend listener on port `5142`.

## Free Cloud Deployment (Render API + TiDB Cloud + Vercel frontend)

The .NET solution targets **.NET 10**. It already uses Oracle's `MySql.EntityFrameworkCore` provider and has an initial MySQL migration; there is no SQL Server/PostgreSQL migration to replace. The provider remains unchanged because the current Pomelo stable release is for EF Core 9, while this project is on EF Core 10.

### 1. Create a MySQL-compatible free database

For a strict no-cost setup, use TiDB Cloud Serverless if its current free quota and regional availability meet your needs:

1. Create a TiDB Cloud account and a Serverless cluster.
2. Create the application database, user, and password in the cluster's SQL editor or connection settings.
3. In the network access controls, allow the Render service to connect. Prefer the narrowest supported allowlist; keep TLS enabled.
4. Copy the cluster's connection host, port, username, and password. TiDB Serverless uses the MySQL protocol; use the exact values shown in its Connect panel.

Aiven's current MySQL plans are paid; its free MySQL tier is not available in the published MySQL pricing list. Check provider pricing before creating anything that can incur charges.

The connection string for Render must contain `SslMode=Required`, for example:
   ```text
   Server=YOUR_TIDB_HOST;Port=4000;Database=ITHelpDeskDB;Uid=YOUR_TIDB_USER;Pwd=YOUR_TIDB_PASSWORD;SslMode=Required;
   ```

### 2. Push the repository to GitHub

Commit and push the project to a GitHub repository that Render and Vercel can access. Never commit `.env`, passwords, or real connection strings.

From the repository root in PowerShell, inspect the changes, stage only the deployment-related files, then commit and push:

```powershell
git status
git add .dockerignore docker-compose.yml Dockerfile.render render.yaml README.md ITHelpDesk.API/Program.cs ITHelpDesk.Infrastructure/DependencyInjection.cs frontend/Dockerfile frontend/package.json frontend/scripts/build.mjs frontend/src/app/core/config/api-config.ts frontend/src/app/core/interceptors/jwt.interceptor.ts frontend/src/app/core/services/signalr.service.ts frontend/vercel.json
git commit -m "Prepare Render and Vercel deployment"
git push origin main
```

If your GitHub default branch is not `main`, push that branch instead. Confirm `.env` is not listed by `git status` before pushing.

### 3. Deploy the API on Render

1. In Render, choose **New → Blueprint**, select the GitHub repository, and confirm the `render.yaml` Blueprint.
2. When prompted, set these values:
   - `ConnectionStrings__Default`: the MySQL string above, with TLS required.
   - `Jwt__Key`: a random secret of at least 32 bytes.
   - `Cors__AllowedOrigins`: the Vercel frontend origin, e.g. `https://your-app.vercel.app` (comma-separated if there is more than one).
   - `Auth__FrontendBaseUrl`: the same Vercel origin.
   - `Seed__SuperAdmin__Email` and `Seed__SuperAdmin__Password`: the first admin credentials.
3. Deploy and copy the Render service URL (for example `https://resolvex-api.onrender.com`).

`Dockerfile.render` builds Angular and .NET 10 in separate build stages, then publishes the API with the app's static files. Render reads its `PORT` environment variable; EF migrations are applied at startup with logged retries and a clear startup failure if the database remains unavailable.

### 4. Deploy the Angular frontend on Vercel

1. Import the same GitHub repository into Vercel.
2. Set **Root Directory** to `frontend`.
3. Set the build command to `npm run build` and output directory to `dist/frontend/browser` (install command: `npm ci`).
4. Add the environment variable `API_URL` with the Render service URL, without a trailing slash, e.g. `https://resolvex-api.onrender.com`.
5. Deploy. `API_URL` is injected into the Angular build and is used for API and SignalR calls.
6. Update Render's `Cors__AllowedOrigins` and `Auth__FrontendBaseUrl` to the final Vercel URL, then redeploy/restart the Render service.

### 5. Verify deployment

- Vercel page loads and client-side routes work after refresh.
- Render logs show successful database migrations and seeding.
- Sign in with the seeded administrator account.
- Browser Network tab shows API requests going to the Render URL and succeeding without CORS errors.
- SignalR notification connection succeeds after sign-in.
- Confirm database tables and a test record persist after restarting the Render service.
- Uploads are **not durable** on Render Free; see limitations below.

### Free-tier limitations

- Render Free web services sleep after 15 minutes without inbound traffic; the first request after sleep can take about a minute to wake up. Workspace free instance hours and bandwidth/build quotas also apply.
- Render Free services have ephemeral storage and cannot attach a persistent disk. Locally stored ticket attachments/logs can disappear after sleep, restart, or deploy. Do not treat this configuration as production-grade file storage.
- Ticket attachments are written under `/app/storage`, so they are not durable on Render Free. Serilog's file logs are also ephemeral; use Render's console log stream for diagnostics. Audit log records are stored in MySQL and persist with that database.
- The SLA monitor is a hosted background service inside the Render web process. Free-service sleep pauses it, so SLA warnings/escalations can be delayed until the service wakes. Do not depend on it for time-critical alerting on the free tier.
- TiDB Cloud Serverless quotas, auto-pause/resume behavior, and connection availability depend on its current free plan. A paused or quota-limited database can delay/fail app startup or requests.
- Vercel Free usage is subject to its current plan limits. Provider pricing and free-tier terms change; verify them before launch. Aiven MySQL is currently a paid option according to its published MySQL plan list.
- “100% free” is subject to remaining within all provider quotas; this setup has no uptime or data-durability guarantee.

## Local Development Setup (Without Docker for App)

Use the Docker Compose steps above to run the API, frontend, and local MySQL together. To run the application processes directly instead:

1. Start only the local database:
   ```powershell
   docker compose up -d db
   ```
2. To run the API directly (instead of the API container), set `ConnectionStrings:Default` in user-secrets to a local MySQL connection string, then set `Jwt:Key` and `Seed:SuperAdmin:Password`. For example:
   ```powershell
   dotnet user-secrets --project .\ITHelpDesk.API set "ConnectionStrings:Default" "Server=localhost;Port=3306;Database=ITHelpDeskDB;Uid=root;Pwd=<local-db-password>;SslMode=None;"
   dotnet user-secrets --project .\ITHelpDesk.API set "Jwt:Key" "<random-secret-at-least-32-characters>"
   dotnet user-secrets --project .\ITHelpDesk.API set "Seed:SuperAdmin:Password" "<strong-admin-password>"
   dotnet user-secrets --project .\ITHelpDesk.API set "Database:AutoMigrate" "true"
   dotnet run --project .\ITHelpDesk.API\ITHelpDesk.API.csproj --launch-profile http
   ```
   In another terminal, run Angular:
   ```powershell
   Set-Location .\frontend
   npm.cmd ci
   npm.cmd start
   ```
3. Run tests from the solution root:
   ```powershell
   dotnet test
   ```

---

## Security Measures & AI Privacy Note

- **IDOR Prevention**: Every `/api/tickets/{id}` and attachment endpoint runs `IAuthorizationService.AuthorizeAsync(User, ticket, "TicketAccess")`, returning `404` on unauthorized access to avoid leaking ticket existence.
- **Role Escalation Prevention**: Public registration DTO omits `Role` and always assigns `Employee`. `POST /api/users` enforces strict creator-role permissions and blocks API creation of `SuperAdmin`.
- **File Upload Hardening**: Rejects `.exe`, `.js`, `.bat`, `.ps1` and verifies extension, MIME type, magic bytes, and 5 MB limit; stores files under `Guid` names outside `wwwroot`.
- **Append-Only Audit Trail**: `AuditSaveChangesInterceptor` records `Ticket`, `ApplicationUser`, and `SlaPolicy` mutations while excluding password hashes and security stamps. No update/delete endpoints exist for audit logs.
- **AI Privacy**: When optional `Ai:ApiKey` and `Ai:Endpoint` are configured, ticket title and description are sent to the configured LLM inside XML delimiters (`<ticket_title>`, `<ticket_description>`) to mitigate prompt injection. Without an API key, classification runs 100% locally via the rule engine.

---

## Future Work

- Multi-factor authentication (TOTP/Authenticator app)
- Refresh token rotation with revocation store
- Active session management & device revoke UI

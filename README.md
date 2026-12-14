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

1. Copy `.env.example` to `.env` and fill in strong secrets (`DB_PASSWORD`, `JWT_KEY` >= 32 chars, `SEED_SUPERADMIN_PASSWORD`).
2. Build and start the stack:
   ```powershell
   docker compose build
   docker compose up -d
   docker compose ps
   ```
3. Open `http://localhost:4200` in your browser.
4. **Never run `docker compose down -v`** if you want to keep MySQL data and uploaded attachments (`mysql_data` and `ticket_storage` volumes).

## Local Development Setup (Without Docker for App)

1. Start MySQL 8.4:
   ```powershell
   docker run -e MYSQL_ROOT_PASSWORD=YourStrong!Pass123 -e MYSQL_DATABASE=ITHelpDeskDB -p 3306:3306 --name mysql-dev -v mysql_dev_data:/var/lib/mysql -d mysql:8.4
   ```
2. Configure backend secrets & run migrations:
   ```powershell
   cd ITHelpDesk
   dotnet user-secrets --project ITHelpDesk.API set "Jwt:Key" "ReplaceWith_YourOwn32PlusCharSecretKey!"
   dotnet user-secrets --project ITHelpDesk.API set "Seed:SuperAdmin:Password" "SuperAdmin!Pass123"
   dotnet ef migrations add InitialCreate -p ITHelpDesk.Infrastructure -s ITHelpDesk.API
   dotnet ef database update -p ITHelpDesk.Infrastructure -s ITHelpDesk.API
   dotnet run --project ITHelpDesk.API
   dotnet run --project ".\ITHelpDesk\ITHelpDesk.API\ITHelpDesk.API.csproj" --launch-profile http
   ```
3. Run Angular frontend:
   ```powershell
   cd ITHelpDesk/frontend
   npm install
   npm.cmd 
   start
   ```
4. Run all unit & integration tests:
   ```powershell
   cd ITHelpDesk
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

---

## 4-Minute Interview Demo Script

1. **0:00–0:45 (Auth & Security)**: Register an employee (show email domain validation & role lock), sign in, and show RBAC/IDOR protection.
2. **0:45–1:45 (Incident Creation & Auto-Assign)**: Create a High/Critical Network ticket, run AI classification + KB suggestions + duplicate check, and show automatic `INC-2026-0001` assignment to the lowest-workload skilled agent.
3. **1:45–2:45 (Agent Workflow & SignalR)**: Switch to Agent portal, accept ticket, post internal note vs public comment, upload an attachment, and show live SignalR notification bell updates.
4. **2:45–3:30 (SLA, Escalation & Resolution)**: Show SLA countdown, resolve -> employee rate (1–5) -> close.
5. **3:30–4:00 (Analytics, Audit & Docker Persistence)**: Open Admin analytics charts, export Excel/PDF, inspect append-only audit logs, and restart Docker containers to demonstrate MySQL volume persistence.

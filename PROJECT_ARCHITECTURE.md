# ResolveX - Complete Project Documentation

## 1. Project Overview

ResolveX is a full-stack enterprise support system for creating, assigning, tracking, resolving, and reporting IT incidents. It supports employees, support agents, managers, administrators, and super administrators.

The application provides:

- Employee registration, email confirmation, login, password recovery, and secure JWT sessions
- Ticket creation with category, sub-category, department, priority, description, and attachments
- AI-assisted classification, knowledge-base suggestions, and duplicate detection
- Automatic and manual assignment to support agents
- Agent ticket lifecycle, comments, history, transfer, accept/reject, and resolution
- SLA policies, business-hour calculations, warning, breach, escalation, and background monitoring
- Real-time notifications with SignalR
- Knowledge base publishing and feedback
- Admin dashboards, reports, exports, users, skills, departments, categories, SLA settings, holidays, and audit logs
- Light/dark dashboard theme and responsive Angular UI

---

## 2. Technology Stack

| Area | Technology |
|---|---|
| Backend framework | ASP.NET Core Web API, .NET 10 |
| Language | C# |
| Database | MySQL 8.4 |
| ORM | Entity Framework Core 10 |
| Authentication | ASP.NET Core Identity + JWT Bearer |
| Authorization | Role policies + resource-based `TicketAccessHandler` |
| Real-time | ASP.NET Core SignalR |
| Validation | FluentValidation |
| Logging | Serilog Console + rolling files |
| Reporting | ClosedXML (`xlsx`) + QuestPDF (`pdf`) |
| Frontend | Angular 19 standalone components |
| UI | Angular Material |
| Charts | Chart.js / `ng2-charts` |
| Frontend real-time | `@microsoft/signalr` |
| Containerization | Docker, Docker Compose |
| Web server/container | Nginx for Angular static files |
| Tests | xUnit, integration tests, SQLite test provider |

---

## 3. Repository Structure

```text
ITHelpDesk/
├── ITHelpDesk.API/                 # Web API composition root and HTTP controllers
├── ITHelpDesk.Application/         # DTOs, interfaces, validators, application contracts
├── ITHelpDesk.Domain/              # Entities, enums, constants, domain rules
├── ITHelpDesk.Infrastructure/      # EF Core, MySQL, services, SLA worker, storage, SignalR
├── ITHelpDesk.Tests/               # Unit and integration tests
├── frontend/                       # Angular 19 frontend
│   └── src/app/
│       ├── core/                   # Auth, guards, interceptors, models, API services
│       ├── features/               # Auth, employee, agent, admin, ticket, KB pages
│       └── shared/                 # Shell/layout and shared components
├── backend/Dockerfile              # API container build
├── frontend/Dockerfile             # Angular/Nginx container build
├── frontend/nginx.conf             # SPA and API proxy configuration
├── docker-compose.yml              # MySQL, API, frontend orchestration
├── .env.example                    # Required environment variables
└── ITHelpDesk.sln                  # .NET solution
```

---

## 4. Clean Architecture and Request Flow

```mermaid
flowchart LR
    U[User Browser] --> A[Angular 19 SPA]
    A -->|HTTP /api/*| API[ASP.NET Core API]
    A -->|WebSocket /hubs/*| HUB[SignalR Notification Hub]
    API --> APP[Application Contracts / DTOs / Validators]
    APP --> DOM[Domain Entities / Enums / Constants]
    API --> INF[Infrastructure Services]
    INF --> DB[(MySQL 8.4)]
    INF --> FS[Local Attachment Storage]
    INF --> MAIL[Console Email Sender / Email Link]
    INF --> AI[Optional External AI API]
    HUB --> INF
```

### Layer Responsibilities

#### Domain Layer

- Contains business entities and enums.
- Has no dependency on ASP.NET, EF Core, or Angular.
- Defines roles, ticket statuses, priorities, and domain constants.

#### Application Layer

- Defines DTO request/response records.
- Defines service interfaces.
- Defines FluentValidation rules.
- Does not perform database access directly.

#### Infrastructure Layer

- Implements application interfaces.
- Contains `AppDbContext`, EF Core mappings, MySQL provider, migrations, and seed logic.
- Implements authentication, ticket workflow, assignment, SLA, notifications, storage, reporting, dashboard, AI, and audit services.

#### API Layer

- Composition root (`Program.cs`).
- HTTP controllers, authorization, middleware, Swagger, CORS, rate limiting, SignalR mapping.
- Converts domain/application results into HTTP responses.

#### Frontend

- Angular standalone components.
- Route guards and role guards.
- JWT interceptor.
- API services.
- Reactive forms and signals.
- Responsive dashboard, auth pages, ticket pages, admin pages, and knowledge base.

---

## 5. Authentication and Authorization

### Roles

The system has five roles:

1. `SuperAdmin`
2. `ITAdmin`
3. `SupportManager`
4. `SupportAgent`
5. `Employee`

Public registration always creates an `Employee`. The role is not accepted from the public registration request.

### Authentication Flow

1. User registers with full name, company email, employee ID, department, and password.
2. Backend validates email domain and password policy.
3. ASP.NET Core Identity creates the account and sends a confirmation link/token.
4. User confirms email using `/api/auth/confirm-email`.
5. User logs in through `/api/auth/login`.
6. Backend returns a signed JWT and user details.
7. Angular stores token and user in `localStorage`.
8. JWT interceptor adds `Authorization: Bearer <token>` to `/api` requests.
9. Backend validates issuer, audience, signing key, expiry, and claims.

### Password Recovery

- `forgot-password` creates a reset token and sends the reset link.
- `reset-password` validates email/token and sets the new password.
- Passwords must contain at least 10 characters, uppercase, lowercase, digit, and symbol.

### Route Protection

Angular guards:

- `authGuard`: redirects unauthenticated users to `/auth/login`.
- `roleGuard`: checks required route roles and redirects unauthorized users to their default route.

Backend authorization:

- `[Authorize]` protects authenticated APIs.
- Role attributes protect admin, manager, and agent operations.
- `TicketAccessHandler` performs resource-based ticket authorization.
- Unauthorized ticket access returns `404`, avoiding information leakage.

### Security Controls

- JWT issuer/audience/signature validation
- 30-minute JWT expiry by default
- ASP.NET Identity lockout after repeated failed attempts
- Fixed-window rate limiting
- CORS allowlist
- Security headers middleware
- Global exception middleware
- FluentValidation request validation
- Append-only audit logging
- Strict role hierarchy for user creation
- Magic-byte, MIME, extension, and size validation for attachments

---

## 6. Frontend Architecture

### Angular Routes

```text
/auth/login
/auth/register
/auth/verify-email
/auth/forgot-password
/auth/reset-password

/employee
/employee/create

/agent

/admin
/admin/users
/admin/settings
/admin/audit-logs

/tickets/:id
/kb
/notifications
```

The shell component wraps authenticated pages and provides:

- Responsive sidebar
- Navigation links based on user role
- Notification bell
- Theme toggle
- User profile menu
- Illustrated avatar
- Logout action

### Frontend Modules and Services

- `AuthService`: login, registration, token storage, current user, roles, default route
- `jwtInterceptor`: attaches bearer token
- `errorInterceptor`: handles unauthorized responses
- `SignalRService`: notification hub connection and unread count
- `DashboardApiService`: dashboard statistics and report exports
- `TicketApiService`: ticket CRUD, comments, status, assignment, rating, attachments
- `LookupApiService`: departments, categories, subcategories, SLA policies, holidays
- `KbApiService`: knowledge base operations
- `AiApiService`: AI classification
- `NotificationApiService`: notification list/read operations

### UI System

- Angular Material components
- Responsive split-panel authentication pages
- Dark/light dashboard theme saved in `localStorage`
- Animated dashboard cards and table rows
- Avatar asset from `frontend/src/assets/avatar.svg`
- Global card, table, button, form, paginator, and focus styling
- Mobile layouts for sidebar, filters, statistics, and auth pages

---

## 7. Ticket Domain and Lifecycle

### Ticket Statuses

```text
Open -> Assigned -> InProgress -> Pending -> Resolved -> Closed
                   \-> Reopened
Cancelled can terminate an active ticket.
```

The backend workflow service enforces valid transitions.

### Ticket Priorities

- Low
- Medium
- High
- Critical

### Ticket Creation

An employee submits:

- Title
- Description
- Category
- Optional sub-category
- Priority
- Optional department
- Optional attachment

The backend:

1. Validates category/sub-category and department.
2. Resolves department from request or employee profile.
3. Generates a unique ticket number (`INC-YYYY-0001`).
4. Creates ticket with `Open` status.
5. Writes ticket history.
6. Creates SLA record.
7. Runs automatic assignment.
8. Sends critical-ticket notifications if needed.
9. Returns the created ticket.

### Ticket Numbering

The database uses `TicketSequence` for year-based concurrency-safe numbering. This prevents duplicate ticket numbers when multiple employees create tickets concurrently.

### Ticket Workflow

Supported operations:

- Update ticket details
- Change status
- Cancel ticket
- Reopen ticket
- Assign ticket manually
- Transfer ticket to another agent
- Accept assignment
- Reject assignment
- Link parent ticket
- Add comments
- Read history
- Rate resolved ticket
- Upload/download attachments

### Comments

Comments are visible according to role and ticket access. Internal comments and public employee comments are separated by the ticket service.

### History

`TicketHistory` records:

- Creation
- Status changes
- Assignment changes
- Escalation
- Reopen/cancel actions
- Other workflow events

---

## 8. Automatic Assignment

The assignment service selects an active agent based on:

1. Agent availability
2. Category skill match
3. Lowest active workload
4. Oldest assignment timestamp as tie-breaker

The system supports:

- Automatic assignment after ticket creation
- Manual assignment by manager/admin
- Agent-to-agent transfer
- Accept assignment
- Reject with reassignment

Assignment records are stored in `TicketAssignment`, including current assignment state and assignment history.

---

## 9. SLA, Business Hours, and Escalation

### SLA Policy

An `SlaPolicy` exists per priority and defines:

- Response time
- Resolution time
- Business-hours behavior
- Configurable policy values

### Business Hours

The SLA calculator uses:

- Monday-Friday
- 09:00-18:00
- Configurable timezone
- Holiday exclusions

### SLA Pause

When a ticket enters `Pending`, SLA time can be paused. It resumes when the ticket becomes active again.

### Background SLA Monitoring

`SlaMonitorService` runs as a hosted background service:

- Checks active ticket SLA records
- Sends a warning at 80% elapsed
- Marks breached tickets at 100%
- Creates escalation records
- Updates escalation level
- Sends manager notifications
- Reassigns unassigned breached tickets when possible

The monitor interval is configurable using `Sla:MonitorIntervalSeconds`.

---

## 10. Real-Time Notifications

### SignalR Hub

Endpoint:

```text
/hubs/notifications
```

The hub authenticates the JWT and places the user into a server-verified group:

```text
user-{userId}
```

### Notification Events

Notifications are generated for:

- Ticket assignment
- Ticket status changes
- Critical incidents
- SLA warnings
- SLA breaches/escalations
- Ticket comments or updates

The frontend:

- Loads existing notifications from API
- Connects to SignalR
- Receives `ReceiveNotification`
- Updates unread count
- Supports mark-read and mark-all-read

---

## 11. Knowledge Base and AI Triage

### Knowledge Base

The knowledge base supports:

- Create/update/delete articles
- Category and keyword metadata
- Published/unpublished state
- Search/suggestion for ticket creation
- Helpful/not-helpful feedback
- Role-based editing

### AI Classification

The AI classifier:

- Receives ticket title and description
- Suggests category
- Suggests sub-category
- Suggests priority
- Uses an optional external LLM endpoint/API key
- Falls back to a local keyword-rule engine when external AI is unavailable
- Uses delimiters to reduce prompt-injection risk

The frontend can run AI classification and apply the suggested values.

### Duplicate Detection

The ticket service compares title, description, category, and department to identify likely duplicate tickets before creation.

---

## 12. Dashboard and Reporting

### Employee Dashboard

The employee dashboard shows:

- Total tickets
- Open/assigned/reopened tickets
- In-progress/pending tickets
- Resolved tickets
- Recent ticket table
- Search and status filters
- Pagination
- SLA countdown
- Empty state
- Refresh action
- API fallback calculation from live ticket list

The dashboard refreshes its statistics from `/api/dashboard/employee`. If that endpoint fails or returns no counts, it loads `/api/tickets` and calculates the visible statistics from the live ticket response.

### Agent Dashboard

Shows:

- Assigned active tickets
- Overdue tickets
- Critical assigned tickets
- Unassigned queue
- Resolved-by-me count
- Average resolution hours

### Admin Dashboard

Shows:

- Total/open/resolved tickets
- SLA breach count
- SLA compliance percentage
- Average first response
- Average resolution time
- Reopen percentage
- Status, priority, department, and category distributions
- Agent workload
- Six-month ticket trend

### Exports

Authorized admin/manager users can export:

- Excel report via ClosedXML
- PDF report via QuestPDF

---

## 13. Database Model

The MySQL database is managed through EF Core `AppDbContext`.

### Main Entities

| Entity | Purpose |
|---|---|
| `ApplicationUser` | Identity user, employee details, department, availability |
| `Department` | Organizational department |
| `Category` | Main support category |
| `SubCategory` | Category-specific subcategory |
| `Ticket` | Core incident/support request |
| `TicketComment` | Public/internal comments |
| `TicketHistory` | Append-style workflow audit |
| `TicketAssignment` | Assignment history/current assignment |
| `SlaPolicy` | Priority SLA configuration |
| `TicketSla` | Ticket-specific SLA deadlines and pause state |
| `Escalation` | Escalation history |
| `Notification` | User notification records |
| `Attachment` | File metadata |
| `KnowledgeArticle` | KB article |
| `AuditLog` | Append-only system mutation audit |
| `AgentSkill` | Agent/category skill mapping |
| `Holiday` | SLA holiday calendar |
| `TicketRating` | Employee rating for resolved ticket |
| `TicketSequence` | Year-based ticket-number sequence |

### Important Relationships

```mermaid
erDiagram
    Department ||--o{ ApplicationUser : employs
    ApplicationUser ||--o{ Ticket : creates
    ApplicationUser ||--o{ Ticket : assigned_to
    Category ||--o{ SubCategory : contains
    Category ||--o{ Ticket : categorizes
    Category ||--o{ AgentSkill : requires
    ApplicationUser ||--o{ AgentSkill : has
    Ticket ||--o{ TicketComment : contains
    Ticket ||--o{ TicketHistory : records
    Ticket ||--o{ TicketAssignment : tracks
    Ticket ||--o| TicketSla : has
    SlaPolicy ||--o{ TicketSla : defines
    Ticket ||--o{ Escalation : escalates
    Ticket ||--o{ Attachment : stores
    Ticket ||--o| TicketRating : receives
    ApplicationUser ||--o{ Notification : receives
```

### Concurrency

- `Ticket.RowVersion` is a concurrency token.
- `SaveChanges` increments the token for modified tickets.
- Concurrent updates that use stale versions can receive `409 Conflict`.

---

## 14. API Endpoint Groups

### Auth

| Method | Endpoint | Purpose |
|---|---|---|
| POST | `/api/auth/register` | Employee registration |
| POST | `/api/auth/confirm-email` | Confirm email token |
| POST | `/api/auth/login` | Login and JWT |
| POST | `/api/auth/forgot-password` | Send reset link |
| POST | `/api/auth/reset-password` | Reset password |
| POST | `/api/auth/change-password` | Change authenticated password |

### Tickets

| Method | Endpoint | Purpose |
|---|---|---|
| POST | `/api/tickets` | Create ticket |
| GET | `/api/tickets` | Filtered/paged ticket list |
| GET | `/api/tickets/duplicates` | Duplicate suggestions |
| GET | `/api/tickets/{id}` | Ticket details |
| PUT | `/api/tickets/{id}` | Update ticket |
| POST | `/api/tickets/{id}/status` | Change status |
| POST | `/api/tickets/{id}/cancel` | Cancel |
| POST | `/api/tickets/{id}/reopen` | Reopen |
| POST | `/api/tickets/{id}/assign` | Manual assign |
| POST | `/api/tickets/{id}/transfer` | Agent transfer |
| POST | `/api/tickets/{id}/accept` | Accept assignment |
| POST | `/api/tickets/{id}/reject` | Reject assignment |
| POST | `/api/tickets/{id}/link-parent` | Link parent ticket |
| POST | `/api/tickets/{id}/comments` | Add comment |
| GET | `/api/tickets/{id}/comments` | Comments |
| GET | `/api/tickets/{id}/history` | Ticket history |
| POST | `/api/tickets/{id}/rate` | Rate ticket |

### Lookups and Administration

- `GET/POST/PUT /api/lookups/departments`
- `GET/POST/PUT /api/lookups/categories`
- `POST/PUT /api/lookups/subcategories`
- `GET/PUT /api/lookups/sla-policies`
- `GET/POST/DELETE /api/lookups/holidays`

### Users

- `POST /api/users`
- `GET /api/users`
- `GET /api/users/{id}`
- `PUT /api/users/{id}`
- `PATCH /api/users/{id}/active`
- `PUT /api/users/{id}/skills`
- `PATCH /api/users/{id}/availability`
- `PATCH /api/users/me/availability`

### Knowledge Base

- `GET /api/kb`
- `GET /api/kb/suggest`
- `GET /api/kb/{id}`
- `POST /api/kb`
- `PUT /api/kb/{id}`
- `DELETE /api/kb/{id}`
- `POST /api/kb/{id}/feedback`

### Notifications and Dashboard

- `GET /api/notifications`
- `GET /api/notifications/unread-count`
- `PATCH /api/notifications/{id}/read`
- `PATCH /api/notifications/read-all`
- `GET /api/dashboard/employee`
- `GET /api/dashboard/agent`
- `GET /api/dashboard/admin`
- `GET /api/reports/export/excel`
- `GET /api/reports/export/pdf`

### Attachments and AI

- `POST /api/tickets/{ticketId}/attachments`
- `GET /api/tickets/{ticketId}/attachments`
- `GET /api/attachments/{attachmentId}/download`
- `POST /api/ai/classify`

---

## 15. Configuration

### Required Environment Variables

```env
DB_PASSWORD=StrongMySqlPassword
JWT_KEY=AtLeast32CharactersLongSecretKey
SEED_SUPERADMIN_EMAIL=superadmin@company.com
SEED_SUPERADMIN_PASSWORD=StrongSuperAdminPassword
```

### Backend Configuration Keys

| Key | Purpose |
|---|---|
| `ConnectionStrings:Default` | MySQL connection |
| `Jwt:Key` | JWT signing key |
| `Jwt:Issuer` | JWT issuer |
| `Jwt:Audience` | JWT audience |
| `Jwt:ExpiryMinutes` | JWT lifetime |
| `Cors:AllowedOrigins` | Allowed frontend origins |
| `Auth:FrontendBaseUrl` | Email-link frontend URL |
| `Auth:AllowedEmailDomains` | Registration domains |
| `Seed:SuperAdmin:*` | Initial super-admin account |
| `Database:AutoMigrate` | Apply migrations on startup |
| `Storage:RootPath` | Attachment storage location |
| `Sla:MonitorIntervalSeconds` | SLA background monitor interval |
| `Ai:ApiKey` | Optional external AI key |
| `Ai:Endpoint` | Optional external AI endpoint |

### Frontend Proxy

Development proxy:

- `/api` -> `http://localhost:5142`
- `/hubs` -> `http://localhost:5142` with WebSocket support

Angular production build is served by Nginx.

---

## 16. Local Development Setup

### Prerequisites

- .NET 10 SDK
- Node.js 20+ and npm
- MySQL 8.4 or Docker
- Angular CLI (optional because local npm scripts can run it)

### 1. Configure backend secrets

```powershell
cd C:\Users\RITIKA\OneDrive\Desktop\IT_HELP_DESK\ITHelpDesk

dotnet user-secrets --project ITHelpDesk.API set "ConnectionStrings:Default" "Server=localhost;Port=3306;Database=ITHelpDeskDB;Uid=root;Pwd=YourPassword;"
dotnet user-secrets --project ITHelpDesk.API set "Jwt:Key" "YourLongSecureJwtKeyAtLeast32Characters"
dotnet user-secrets --project ITHelpDesk.API set "Seed:SuperAdmin:Email" "superadmin@company.com"
dotnet user-secrets --project ITHelpDesk.API set "Seed:SuperAdmin:Password" "StrongSuperAdmin!Pass123"
```

### 2. Run database migration

```powershell
dotnet ef migrations add InitialCreate -p ITHelpDesk.Infrastructure -s ITHelpDesk.API
dotnet ef database update -p ITHelpDesk.Infrastructure -s ITHelpDesk.API
```

### 3. Run backend

```powershell
dotnet run --project ITHelpDesk.API
```

The API launch profile normally runs on `http://localhost:5142`.

### 4. Run frontend

```powershell
cd frontend
npm install
npm.cmd run start
```

Open:

```text
http://localhost:4200
```

### 5. Run tests

```powershell
dotnet test ITHelpDesk.sln
```

---

## 17. Docker Deployment

### Build and start

```powershell
Copy-Item .env.example .env
# Edit .env with strong secrets

docker compose build
docker compose up -d
docker compose ps
```

Open:

```text
http://localhost:4200
```

### Docker Services

- `db`: MySQL 8.4 with persistent `mysql_data`
- `backend`: ASP.NET Core API with persistent `ticket_storage`
- `frontend`: Angular build served by Nginx

### Persistence

Do not use `docker compose down -v` unless you intentionally want to delete database and attachment data.

---

## 18. Error Handling

### Global Exception Middleware

The API converts exceptions into consistent `ProblemDetails` responses:

- `400` validation/bad request
- `401` unauthorized
- `403` forbidden
- `404` not found
- `409` concurrency conflict
- `429` rate limit exceeded
- `500` unexpected server error

### Frontend Error Handling

- Login/register/reset pages show inline errors
- Dashboard has refresh and error fallback
- JWT error interceptor handles unauthorized session expiry
- Loading and empty states are shown for async operations

---

## 19. Audit and Logging

### Audit Logging

`AuditSaveChangesInterceptor` writes append-only audit records for significant entity mutations:

- Ticket
- Application user
- SLA policy

Sensitive fields such as password hashes and security stamps are excluded.

### Serilog

Serilog writes:

- Console logs
- Rolling files in `ITHelpDesk.API/logs`
- 14-day retained log history

---

## 20. Attachment Storage

Attachments are stored outside `wwwroot`.

Security checks:

- Allowed extension
- MIME type
- Magic bytes
- Maximum file size (5 MB)
- Generated GUID file name
- Authenticated download
- Ticket-access authorization

The storage root is configurable using `Storage:RootPath`.

---

## 21. Complete Working Flow

### Employee Journey

1. Register account.
2. Confirm email.
3. Login.
4. Open employee dashboard.
5. Create a ticket.
6. Run AI classification or use KB suggestions.
7. Submit ticket.
8. Ticket receives `INC-YYYY-0001` number.
9. SLA is created.
10. Ticket is automatically assigned.
11. Employee sees ticket in dashboard.
12. Employee follows ticket status and SLA.
13. Employee adds comments or attachments.
14. Agent resolves ticket.
15. Employee rates resolved ticket.

### Agent Journey

1. Login as support agent.
2. Open agent portal.
3. View assigned and available work.
4. Accept/reject assignment.
5. Update ticket status.
6. Add comments and attachments.
7. Resolve or transfer ticket.
8. Receive real-time notifications.

### Manager/Admin Journey

1. Login as manager/admin.
2. Open analytics dashboard.
3. Monitor SLA compliance and workload.
4. Assign/reassign tickets.
5. Manage users and agent skills.
6. Manage departments/categories/SLA/holidays.
7. Export Excel/PDF reports.
8. Review audit logs.

---

## 22. Testing Strategy

The test project includes:

- API integration tests
- Authentication and role hierarchy tests
- Ticket workflow tests
- Auto-assignment tests
- Attachment/file tests
- SLA and concurrency-related tests

Run:

```powershell
dotnet test ITHelpDesk.sln
```

---

## 23. Production Checklist

- Replace all example secrets.
- Use a strong JWT key of at least 32 characters.
- Use HTTPS and trusted reverse proxy settings.
- Restrict CORS origins.
- Use persistent MySQL and attachment volumes.
- Configure a real email sender instead of console email.
- Configure external AI endpoint/key if AI classification is required.
- Configure backup/restore for MySQL and attachment storage.
- Enable centralized log collection.
- Review rate limits for production traffic.
- Add refresh-token rotation if long-lived sessions are required.
- Add MFA for privileged roles if required.

---

## 24. Current UI Features

- Modern responsive login/register/verify/forgot/reset pages
- Split-panel auth design with onboarding steps
- Employee dashboard with animated statistics
- Live ticket count and fallback statistics
- Light/dark mode saved across sessions
- Illustrated local avatar
- Modern sidebar navigation with labels and icons
- Responsive mobile navigation and page layouts
- Loading, error, empty, and success states
- Accessible focus indicators and labels

---

## 25. Future Enhancements

- Refresh-token rotation and revocation
- MFA/TOTP
- Active session/device management
- Push notifications
- Multi-language support
- Advanced queue scheduling
- Elasticsearch/OpenSearch for ticket search
- S3/Azure Blob storage for attachments
- Redis cache and distributed rate limiting
- CI/CD pipeline with automated deployments
- OpenTelemetry distributed tracing

---

## 26. Quick Reference Commands

```powershell
# Restore/build solution
dotnet restore ITHelpDesk.sln
dotnet build ITHelpDesk.sln

# Run tests
dotnet test ITHelpDesk.sln

# Run API
dotnet run --project ITHelpDesk.API

# Run frontend
cd frontend
npm.cmd run start

# Build frontend
npm.cmd run build

# Docker
docker compose build
docker compose up -d
docker compose ps
docker compose logs -f backend
```

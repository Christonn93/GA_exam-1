# Kursplassen

REST API for course publishing and participant registration, with authentication, course ownership and self-service registrations.

## Table of contents

- [Project status](#project-status)
- [Technology stack](#technology-stack)
- [Architecture](#architecture)
- [Project structure](#project-structure)
- [Getting started](#getting-started)
  - [Prerequisites](#prerequisites)
  - [1. Restore tools and dependencies](#1-restore-tools-and-dependencies)
  - [2. Start SQLite](#2-start-sqlite)
  - [3. Check database configuration](#3-check-database-configuration)
  - [4. Apply database migrations](#4-apply-database-migrations)
  - [5. Run the API](#5-run-the-api)
- [Testing](#testing)
- [Demo data](#demo-data)
- [Database](#database)
- [Supporting files](#supporting-files)
- [AI usage](#ai-usage)

## Project status

**In progress.**

Implemented so far:

- **HTTP surface (Minimal API)**: health check, root landing page, auth endpoints (`/api/auth/register`, `/api/auth/login`, `/api/auth/token`, `/api/auth/token/refresh`), course endpoints (`GET`/`POST /api/courses`, `GET /api/courses/mine`, `GET`/`PUT`/`PATCH`/`DELETE /api/courses/{courseId}`), registration endpoints (`POST /api/courses/{courseId}/registrations`, `GET /api/registrations/mine`, `DELETE /api/registrations/{registrationId}`).
- **Cross-cutting concerns**: structured request logging, global exception handling (RFC 7807 `ProblemDetails`), rate limiting (fixed window, 100 req/min per partition, `429` on rejection), dev-only Swagger UI + Scalar, health check.
- **Domain**: entities, DTOs, services and exceptions aligned with the assignment ER diagram; auth (BCrypt hashing, JWT), course and registration business logic.
- **Data**: EF Core + SQLite, code-first, migration applied.
- **Demo data**: idempotent seeder for the assignment appendix (6 users, 6 courses, 5 registrations), enabled in Development via `SeedData:Enabled`.

Still pending: final documentation prose, video, submission packaging.

## Technology stack

- ASP.NET Core 10 (Minimal API)
- Entity Framework Core 10 + Microsoft.EntityFrameworkCore.Sqlite (SQLite)
- SQLite 3
- xUnit, Moq, WebApplicationFactory (integration tests); SQLite for isolated integration tests
- FluentValidation
- ASP.NET Core rate limiting (built-in)
- JWT bearer (`Microsoft.AspNetCore.Authentication.JwtBearer` + IdentityModel) + BCrypt.Net
- Scalar.AspNetCore (OpenAPI UI in development)

## Architecture

The solution follows a layered structure:

- **`Kursplassen.Api`** – presentation layer: endpoints, middleware, authentication, composition root.
- **`Kursplassen.Core`** – domain layer: entities, enums, DTOs, services, interfaces, domain exceptions (no infrastructure dependencies).
- **`Kursplassen.Infrastructure`** – data layer: EF Core `DbContext`, configurations, repositories.

Request flow: Minimal API endpoint → service (business rules) → repository (EF Core) → SQLite.

## Project structure

```text
Kursplassen/                                            # Solution root
├── Kursplassen.sln
├── global.json
├── dotnet-tools.json
├── .gitignore
├── .editorconfig
│
├── src/
│   ├── Kursplassen.Api/                                # Presentation layer
│   │   ├── Endpoints/                                  # Minimal API endpoint mappings
│   │   ├── Middleware/                                  # Logging, exception handling, rate limiting
│   │   ├── Authentication/                             # JWT options/services, current user
│   │   ├── Extensions/                                 # Composition root (DI)
│   │   ├── Properties/
│   │   ├── appsettings.json / appsettings.Development.json
│   │   ├── Program.cs
│   │   └── Kursplassen.Api.csproj
│   │
│   ├── Kursplassen.Core/                               # Domain layer
│   │   ├── Entities/
│   │   ├── Enums/
│   │   ├── DTOs/
│   │   ├── Interfaces/
│   │   ├── Services/
│   │   └── Exceptions/
│   │
│   └── Kursplassen.Infrastructure/                     # Data layer
│       ├── Data/
│       ├── Configurations/
│       ├── Repositories/
│       ├── Migrations/
│       ├── Seeding/
│       └── Kursplassen.Infrastructure.csproj
│
├── tests/
│   ├── Kursplassen.UnitTests/
│   └── Kursplassen.IntegrationTests/
│
├── docs/
│   ├── Assignment.md
│   ├── Checklist.md
│   ├── design-refleksjon.md
│   └── Endpoint-defenitions.md
│
├── insomnia/
│   ├── Kursplassen.insomnia.yaml
│   └── README.md
│
├── README.md
├── KI-refleksjon.md
├── requests.http
└── video-link.txt
```

## Getting started

### Prerequisites

- .NET 10 SDK
- EF Core tools (`dotnet tool restore`)
- SQLite 3 — file-based database (`app.db`), no server required.

### 1. Restore tools and dependencies

```bash
dotnet tool restore
dotnet restore
```

### 2. Start SQLite

The API uses a local SQLite database file (`app.db`). No server or container is needed.

### 3. Check database configuration

Confirm the connection string `ConnectionStrings:Kursplassen` points to the SQLite file (default `Data Source=app.db`).

### 4. Apply database migrations

```bash
dotnet ef database update --project src/Kursplassen.Infrastructure --startup-project src/Kursplassen.Api
```

### 5. Run the API

```bash
dotnet run --project src/Kursplassen.Api
```

The API is then available at the configured local URL (e.g. `http://localhost:5029`), with:

- `GET /health` – health check
- `GET /` – landing page
- `/swagger` and `/scalar` – API documentation (Development)
- `/api/...` – API endpoints

## Testing

```bash
dotnet test Kursplassen.sln
```

## Demo data

The assignment appendix (Vedlegg 1) is seeded automatically in Development by
`src/Kursplassen.Infrastructure/Seeding/DatabaseSeeder.cs`. The seeder is
idempotent: users are matched by email, and courses and registrations by fixed
seed IDs, so restarting the API does not duplicate rows.

Enable or disable it in `appsettings.Development.json`:

```json
"SeedData": {
  "Enabled": true
}
```

The base `appsettings.json` sets `Enabled` to `false`, so production is never
seeded.

All seeded accounts use the password `Password1!`.

| Name | Email | Role |
|---|---|---|
| Ida Hansen | `ida@example.com` | Instructor |
| Omar Ali | `omar@example.com` | Instructor |
| Nora Berg | `nora@example.com` | Participant |
| Emil Olsen | `emil@example.com` | Participant |
| Sara Nilsen | `sara@example.com` | Participant |
| Jonas Lund | `jonas@example.com` | Participant |

| Course | Owner | Starts (UTC) | Location | Capacity | Status |
|---|---|---|---|---|---|
| Grunnleggende Python | Ida | 2026-12-15 09:00 | Sandefjord, rom A | 12 | Published |
| Introduksjon til SQL | Omar | 2026-12-16 09:00 | Nettbasert | 2 | Published (full) |
| REST API med ASP.NET Core | Ida | 2026-12-17 09:00 | Sandefjord, rom B | 10 | Draft |
| Git og GitHub | Omar | 2026-12-18 09:00 | Nettbasert | 8 | Cancelled |
| Docker for utviklere | Omar | 2026-11-10 09:00 | Sandefjord, rom A | 10 | Published (past) |
| Sikkerhet i webapplikasjoner | Ida | 2026-12-21 09:00 | Nettbasert | 6 | Published |

Registrations: Nora and Emil on *Grunnleggende Python* (active); Nora and Sara on
*Introduksjon til SQL* (active, capacity 2 → full); Jonas on *Sikkerhet i
webapplikasjoner* (cancelled).

This reproduces the scenarios from the assignment: the public list returns only
the three future published courses; SQL is full; cancelling frees a spot; and
Draft, Cancelled and past courses reject registration.

To start over, stop the API, delete `src/Kursplassen.Api/app.db`, apply the
migration again and run the API. The seeder recreates the demo rows on startup.

## Database

Code-first with EF Core migrations (Microsoft.EntityFrameworkCore.Sqlite provider, SQLite 3).

1. Ensure the SQLite database file is created (via migration below).
2. Apply migrations:

   ```bash
   dotnet ef database update --project src/Kursplassen.Infrastructure --startup-project src/Kursplassen.Api
   ```

## Supporting files

- `README.md` – this file.
- `KI-refleksjon.md` – AI usage reflection.
- `docs/Assignment.md` – exam assignment text.
- `docs/Checklist.md` – progress checklist.
- `docs/design-refleksjon.md` – design reflection.
- `docs/Endpoint-defenitions.md` – endpoint overview.
- `insomnia/Kursplassen.insomnia.yaml` – importable Insomnia collection for all endpoints.
- `insomnia/README.md` – import and usage guide for the collection.
- `requests.http` – sample HTTP requests.
- `video-link.txt` – demo video link.

## AI usage

See [KI-refleksjon.md](KI-refleksjon.md).

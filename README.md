# Kursplassen

REST API for course publishing and participant registration, with authentication, course ownership and self-service registrations.

![screenshot](Screenshot_2026-12-09_at_12-58-26_Kursplassen-API.png)

## Table of contents

- [Project status](#project-status)
- [Technology stack](#technology-stack)
- [Architecture](#architecture)
- [Project structure](#project-structure)
- [Getting started](#getting-started)
    - [Prerequisites](#prerequisites)
    - [1. Restore tools and dependencies](#1-restore-tools-and-dependencies)
    - [2. Database file](#2-database-file)
    - [3. Check database configuration](#3-check-database-configuration)
    - [4. Configure the JWT signing key](#4-configure-the-jwt-signing-key)
    - [5. Apply database migrations](#5-apply-database-migrations)
    - [6. Run the API](#6-run-the-api)
- [Testing](#testing)
- [Demo data](#demo-data)
- [Database](#database)
- [Design decisions](#design-decisions)
- [Known limitations and possible improvements](#known-limitations-and-possible-improvements)
- [Reflection on the exam assignment](#reflection-on-the-exam-assignment)
- [Supporting files](#supporting-files)
- [AI usage](#ai-usage)

## Project status

**Code complete for the assignment scope.** The API, database, seed data and tests are in place. Remaining deliverables: finish `KI-refleksjon.md`, record the 8–12 minute video, and package the ZIP.

Implemented:

- **HTTP surface (Minimal API)**: health check, root landing page, auth endpoints (`/api/auth/register`, `/api/auth/login`, `/api/auth/token`, `/api/auth/token/refresh`), course endpoints (`GET`/`POST /api/courses`, `GET /api/courses/mine`, `GET`/`PUT`/`PATCH`/`DELETE /api/courses/{courseId}`), registration endpoints (`POST /api/courses/{courseId}/registrations`, `GET /api/registrations/mine`, `DELETE /api/registrations/{registrationId}`).
- **Cross-cutting concerns**: structured request logging, global exception handling (RFC 7807 `ProblemDetails`), rate limiting (fixed window, 100 req/min per partition, `429` on rejection), dev-only Swagger UI + Scalar, health check.
- **Domain**: entities, DTOs, services and exceptions aligned with the assignment ER diagram; auth (BCrypt hashing, JWT), course and registration business logic.
- **Data**: EF Core + SQLite, code-first, migration applied.
- **Registration integrity**: a unique index on `(CourseId, ActiveParticipantUserId)` prevents duplicate active registrations, and `RegistrationRepository.TryAddActiveAsync` runs the capacity check and insert in one serializable transaction, so concurrent requests cannot oversell a course.
- **Demo data**: idempotent seeder for the assignment appendix (6 users, 6 courses, 5 registrations), enabled in Development via `SeedData:Enabled`.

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

### 2. Database file

The API uses a local SQLite database file (`app.db`). No server or container is needed.

### 3. Check database configuration

Confirm the connection string `ConnectionStrings:Kursplassen` points to the SQLite file (default `Data Source=app.db`).

### 4. Configure the JWT signing key

`JWT:SecretKey` is intentionally not committed. In Development it is read from
the .NET user-secrets store, which lives outside the repository:

```bash
dotnet user-secrets set "JWT:SecretKey" "$(openssl rand -base64 48)" --project src/Kursplassen.Api
```

For shared or production environments, supply the value through an environment
variable (`JWT__SecretKey`) or your platform's secret manager. The API fails
fast at startup when the key is missing.

### 5. Apply database migrations

```bash
dotnet ef database update --project src/Kursplassen.Infrastructure --startup-project src/Kursplassen.Api
```

### 6. Run the API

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

The suite contains 5 unit tests (Moq) and 20 integration tests that go through the HTTP boundary with `WebApplicationFactory`. Integration tests use a temporary SQLite file, not the development database, and supply their own JWT signing key so they do not depend on user-secrets. They cover authentication, course ownership, validation, registration rules (draft, started, full, duplicate), cancellation, and races for the last seat and duplicate active registrations.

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

## Design decisions

### Database choice

The assignment text names MySQL. This solution uses SQLite after the choice was approved by the course instructor (Ali). The domain model, EF Core configurations, repositories and services are provider-agnostic; moving to MySQL means changing the provider package and connection string and regenerating the migrations.

### Concurrency

Registration is protected at two levels:

- A unique index on `(course_id, active_participant_user_id)` stops a participant from holding two active registrations for the same course.
- `RegistrationRepository.TryAddActiveAsync` counts active registrations and inserts in one serializable transaction, so two participants cannot both take the last seat.

The integration suite contains races for both cases.

### Rate limiting

The API uses one global fixed-window limiter: 100 requests per minute per authenticated user, or per IP address for anonymous requests. Registration and login are anonymous, so repeated attempts share an IP bucket. Rejected requests receive `429 Too Many Requests`, a `Retry-After` header and a `ProblemDetails` body. A stricter auth-only limiter is listed as a possible improvement; the current choice keeps the configuration small and still protects the whole API.

Verified manually: 105 requests to `/api/auth/login` from the same client produced `429` once the window limit was reached.

### Configuration

`appsettings.Development.json` contains the SQLite connection string but no JWT signing key. `JWT:SecretKey` must come from the .NET user-secrets store (Development), an environment variable (`JWT__SecretKey`), or another secret manager. See [Configure the JWT signing key](#4-configure-the-jwt-signing-key).

## Known limitations and possible improvements

- `GET /api/courses/{courseId}` returns any course by id, including drafts and cancelled courses. A stricter policy would return `404` unless the course is published or the caller owns it.
- Course capacity can be updated below the number of active registrations. Available spots are clamped to zero, but the course remains over capacity until registrations are cancelled.
- Rate limiting is global rather than a dedicated auth-only policy. A stricter limiter for `/api/auth/login` and `/api/auth/register` is a natural next step.

## Reflection on the exam assignment

This section contains a short reflection on the exam assignment as a whole: the work process, my own choices, 
and experiences along the way. It also covers any reuse of code from earlier coursework, as requested in the exam instructions.

### **Work process and choices.** 
I chose a layered structure with separate `Api`, `Core` and `Infrastructure` projects to keep the domain logic independent of framework and database code. 
This made the business rules easier to test and would make a later switch from SQLite to MySQL less invasive. The biggest technical challenge was concurrent registrations; 
I solved it with a unique index plus a serializable transaction in `RegistrationRepository.TryAddActiveAsync`, and verified it with integration tests that race for the last seat.

---

### **Experiences along the way.** 
Working with the assignment gave me hands-on experience with Minimal API, JWT bearer authentication, EF Core migrations and isolated integration testing with `WebApplicationFactory`. 
I also learned to be deliberate about where cross-cutting concerns belong (middleware and filters rather than scattered in endpoints) and to keep secrets out of the repository.

---

### **Reuse of code from earlier coursework.**
I did not directly reuse code from earlier, but i followed the same way of setting up SQLite as I did in the last assignment. 
I reused the AI response I got as a reference to AI help since I did get this help from AI in a previouse assignment.

---

## Supporting files

- `README.md` – this file.
- `KI-refleksjon.md` – AI usage reflection.
- `docs/Assignment.md` – exam assignment text.
- `docs/Checklist.md` – progress checklist.
- `docs/Design-refleksjon.md` – design reflection.
- `docs/Endpoint-defenitions.md` – endpoint overview.
- `docs/video-script.md` – video script and recording plan.
- `insomnia/Kursplassen.insomnia.yaml` – importable Insomnia collection for all endpoints.
- `insomnia/README.md` – import and usage guide for the collection.
- `requests.http` – sample HTTP requests.
- `video-link.txt` – demo video link.

## AI usage

See [KI-refleksjon.md](KI-refleksjon.md).
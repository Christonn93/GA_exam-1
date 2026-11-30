# Insomnia collection — Kursplassen API

Importable [Insomnia](https://insomnia.rest/) collection for every endpoint in the
Kursplassen API, with a base environment and scripts that keep the JWT in sync
while you work.

## Files

| File | Purpose |
|---|---|
| `Kursplassen.insomnia.yaml` | Collection, base environment and scripts. Import this. |
| `README.md` | This guide. |

## Import

1. Start the API (Development seeds the assignment demo data):

   ```bash
   dotnet run --project src/Kursplassen.Api
   ```

2. In Insomnia: **Application menu → Import → From File** and select
   `insomnia/Kursplassen.insomnia.yaml`.
3. Open the imported **Kursplassen API** collection, select the
   **Base Environment** and confirm `baseUrl` (`http://localhost:5029`).

The collection is validated against Insomnia's official
`insomnia.schema.5.1.json` schema.

## Seeded accounts

The Development seeder creates these accounts (password `Password1!` for all):

| Email | Role | Useful for |
|---|---|---|
| `nora@example.com` | Participant | Two active registrations (Python, SQL) |
| `ida@example.com` | Instructor | Owns Python, REST API and Security courses |
| `omar@example.com` | Instructor | Owns SQL, Git and Docker courses |
| `emil@example.com` | Participant | One active registration (Python) |
| `sara@example.com` | Participant | One active registration (SQL) |
| `jonas@example.com` | Participant | One cancelled registration (Security) |

The environment defaults point at `nora@example.com` and `ida@example.com`, so
the login requests work immediately.

## Quick start

### Participant flow

1. **Login (participant)** – stores `token`, `refreshToken`, `userId`,
   `userRole` and `sessionDisplayName`.
2. **List published courses** – stores the first course id in `courseId` when it
   is empty.
3. **Get course by id** – shows capacity, registered count and available spots.
4. **List my registrations** – stores the first registration id in
   `registrationId`.
5. **Cancel registration** – frees the spot.
6. **Register for course** – pick a published, future course with free capacity.
7. **Get user by id** – public profile lookup.

To create a fresh participant, run **Register (participant)**. Change `email`
first: the seeded addresses already exist and return `409 Conflict`.

### Instructor flow

1. **Login (instructor)** – uses `instructorEmail` / `instructorPassword`.
   Logging in as an instructor replaces the participant session.
2. **Create course (instructor)** – stores the new id in `courseId`. New courses
   start as `Draft`.
3. **Update / publish course (instructor)** – set `courseStatus` to `1`
   (`Published`) and use future dates.
4. **List audit log (instructor)** – stores the first audit id in `auditId`.
5. **Get audit entry (instructor)**.
6. **Delete course (instructor)** – only works when the course has no active
   registrations.

To switch back, run **Login (participant)** again. The API keeps one active
session per environment because both login requests write the same variables.

## Environment variables

| Variable | Written by | Purpose |
|---|---|---|
| `baseUrl` | you | API root (`http://localhost:5029`). |
| `email`, `password` | you | Participant credentials used by login/register. |
| `registerDisplayName` | you | Display name for **Register**. |
| `instructorEmail`, `instructorPassword` | you | Instructor credentials. |
| `token` | login/refresh scripts | JWT sent as `Authorization: Bearer`. |
| `refreshToken` | login/refresh scripts | Used by the auto-refresh script. |
| `userId` | login/register scripts | Authenticated user id. |
| `userRole` | login/register scripts | `Participant` or `Instructor`. |
| `sessionDisplayName` | login/refresh scripts | Display name of the logged-in user. |
| `registeredUserId` | register script | Id of the newly registered account. |
| `courseId` | list/create scripts | Target course for get/update/delete/register. |
| `courseTitle`, `courseDescription`, `courseStartsAtUtc`, `courseEndsAtUtc`, `courseLocation`, `courseCapacity`, `courseStatus` | you | Body for **Create/Update course**. |
| `registrationId` | register/list scripts | Target registration for cancel. |
| `auditId` | list audit script | Target audit entry. |

Do not paste a JWT into `token` manually; the login scripts do it, and the
collection-level script refreshes it when needed.

## Scripts

- **Login (participant/instructor)** – after-response script stores the session
  fields from the login response.
- **Register (participant)** – on `201` stores the new `userId` and performs a
  login through `insomnia.sendRequest`, so you are ready to make authenticated
  calls immediately. On `409` it logs a warning and leaves the session alone.
- **Collection pre-request** – decodes the JWT `exp` claim. If the token is
  missing or expires within two minutes, it calls
  `POST /api/auth/token/refresh` and stores the new pair. Auth endpoints and the
  logout request are skipped to avoid recursion.
- **Create course** – stores `courseId` and warns that new courses are `Draft`.
- **Register for course** – stores `registrationId`.
- **List my registrations** – stores the first `registrationId`.
- **List audit log** – stores the first `auditId`.
- **Logout / clear session** – clears `token`, `refreshToken`, `userId`,
  `userRole` and `sessionDisplayName`.

## API behaviour to know

- **Course status is numeric in requests**: `0 = Draft`, `1 = Published`,
  `2 = Cancelled`. Responses return the status name (`"Published"`).
- **Role is numeric in the register response** (`0 = Participant`,
  `1 = Instructor`) but a name in login/refresh responses. The login scripts
  store the name, so `userRole` is always `Participant` or `Instructor`.
- **New courses start as `Draft`.** Publish with `PUT` and `courseStatus: 1`.
- **Public course list** returns only `Published` courses whose start is in the
  future. The seeded *Docker for utviklere* course is in the past and the
  *REST API* course is a draft, so neither appears.
- **Course dates** in `courseStartsAtUtc` / `courseEndsAtUtc` must be in the
  future for registration and for the public list. The defaults use 2027.
- **Rate limit**: 100 requests/minute per partition. A `429` means wait a
  minute.
- **Token lifetime**: access token 60 minutes, refresh token 7 days (see
  `JWT` configuration). The pre-request script refreshes before expiry.


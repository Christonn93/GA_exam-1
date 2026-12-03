# Design reflections and improvements

This document captures design choices, trade-offs, and reflections on the
assignment itself — including places where a real-world approach would differ
from the constraints imposed by the exam prompt. It is meant to be read together
with `README.md` and `KI-refleksjon.md`.

---

## Role assignment during registration

### What the assignment requires

The endpoint contract states:

> `POST /api/auth/register` | None | Creates a participant account; the role is
> assigned by the system.

Section 5 makes this explicit:

- The role is set to `Participant` on the server side.
- The client must not be able to choose `Instructor` through the registration
  request.

This is reflected in the implementation: `RegisterRequest` has no role field,
and `AuthService.RegisterAsync` always creates a `UserRole.Participant`.

### The observed limitation

All seed email addresses in the course proposal use the `@example.com` domain.
Because public registration can only ever produce `Participant` accounts, the
only way an `Instructor` account can come into existence is through data
seeding. From a purely functional standpoint this feels limiting: the system
offers no self-service path to instructor accounts.

### A considered alternative

One alternative would be to infer the role from the email domain at registration
time — for example:

- `ida@kurs.instructor.com` → assigned `Instructor`
- any other domain (`@email.com`, `@google.com`, …) → assigned `Participant`

This would make the "system assigns the role" while still allowing instructor
accounts to be created through the public endpoint.

### Why the alternative was rejected

Two reasons:

1. **The exam prompt forbids it.** The instructions explicitly state that
   registration creates participant accounts and that the client cannot choose
   the instructor role. A domain-based rule would not comply with the stated
   structure.

2. **A domain-based rule is still client-controlled input.** The email address
   is supplied by the caller, so a domain heuristic is effectively a role field
   in disguise — anyone could register with a `@kurs.instructor.com` address and
   self-promote. This violates the deeper requirement that *"identity and role
   are taken from the authenticated context, not trusted from the request
   body."*

### The better real-world design

In a production system the answer is not self-service role selection but an
out-of-band provisioning path: an administrator (or an invite flow) creates and
promotes instructor accounts. The exam's "role is assigned by the system"
therefore models a legitimate, security-correct pattern — the ergonomic gap is
that the exam scenario has no admin/invite mechanism, so instructors are
materialized through seed data instead.

### Decision

Keep public registration participant-only, per the assignment. Instructor
accounts are created through the `DatabaseSeeder` (using the seeded
`ida@example.com` / `omar@example.com` identities) so the course-ownership flows
can still be demonstrated.

---

## Managing one's own courses (`GET /api/courses/mine`)

### What the assignment requires

Requirement 3 states that the public course list shows only published, future
courses — drafts, cancelled and past courses must never leak into
`GET /api/courses`. At the same time, requirement 4 grants an instructor the
right to *"lese, endre eller slette bare kurs vedkommende eier"* (read, change
or delete only the courses they own).

### The observed limitation

The required endpoint table has no "list my courses" route. An instructor can
read an individual draft through `GET /api/courses/{id}` (which returns any
course regardless of status), but there is no way to *enumerate* the drafts they
own. In practice this means a freshly created course — which starts as a `Draft`
by design — is invisible everywhere except by guessing its id. That is a real
ergonomic gap when demonstrating the instructor flow.

### Decision

Added an optional, Instructor-only endpoint `GET /api/courses/mine` that returns
every course owned by the authenticated instructor, including drafts, cancelled
and past courses, newest first. It is deliberately **outside** the required
endpoint set: the public `GET /api/courses` keeps its published-and-future
filter exactly as the assignment demands, while the owner gets a private view of
their own work.

---

## Partial updates (`PATCH /api/courses/{courseId}`)

### The observed limitation

The required `PUT /api/courses/{courseId}` is a full replacement: the caller must
resend `title`, `description`, dates, `location` and `capacity` even to flip a
single field such as `status`. This invites two failure modes:

- **Accidental overwrite** — a client that omits a field silently resets it.
- **Awkward demos** — publishing a draft requires echoing the whole payload.

### Considered alternative: JSON Patch (RFC 6902)

A standards-based `PATCH` with `application/json-patch+json` bodies
(`[{"op":"replace","path":"/status","value":1}]`) is the "proper" REST answer,
but it brings real costs to this codebase: a new `Microsoft.AspNetCore.JsonPatch`
dependency, patch-document validation, a less obvious binding story in Minimal
APIs, and weaker reuse of the existing FluentValidation filter.

### Decision

Implemented `PATCH /api/courses/{courseId}` with a nullable-field DTO
(`PatchCourseRequest`): every property is optional, and the service applies only
the fields the caller provided. This is simpler, type-safe, and slots straight
into the existing FluentValidation filter (each field is validated only when
present). The one cross-field rule — end time after start time — cannot be seen
by the per-field validator, so it is re-checked in the service against the
merged entity and surfaces as a `400` with the same `errors` shape as the other
validation failures.

The same ownership and role checks as `PUT` apply: Instructor role required, and
only the owner may modify the course.

---


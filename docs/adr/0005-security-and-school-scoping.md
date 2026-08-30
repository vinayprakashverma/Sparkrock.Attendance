# ADR 0005 — Authentication, authorization, and school scoping

**Status:** Accepted · **Date:** 2026-08-30

## Context

The legacy application had **no** user or authorization model: every writer acted as the shared
`SYSTEM_USER` SQL login and any operator could read or write any school's data. All SQL was
built by string concatenation (injectable). Student PII (names, DOB, free-text notes) was
unprotected.

## Decision

- **AuthN** — JWT bearer. `Jwt:Authority` for a real OIDC provider in non-dev environments;
  a symmetric `Jwt:SigningKey` (user-secrets/env only) for local development, plus a
  Development-only `POST /dev/token` mint endpoint. Fail-closed: with neither configured, every
  authenticated endpoint returns 401.
- **AuthZ** — two policies: `AttendanceRead` (`attendance:read` or `attendance:write` scope)
  and `AttendanceWrite` (`attendance:write` scope).
- **School scoping** — `ICurrentUser` projects `school_id` claims and an
  `attendance:district_admin` claim. Every handler calls `CanAccessSchool(...)` for the target
  school (save) or the student's school (reads) and throws `ForbiddenAccessException` → 403.
- **Attribution** — `RecordedBy` / `LastModifiedBy` come from the authenticated principal, not
  a DB login.
- **Injection** — all data access is EF Core with parameters; no dynamic SQL. Request bodies
  are typed DTOs; there is no XML blob.
- **Abuse controls** — global fixed-window rate limiter; `MaxEntriesPerRequest` cap;
  RFC 7807 problem responses that never echo internal detail on 5xx.

## Consequences

- The API is multi-tenant-safe by default; a teacher token cannot reach another school.
- Alerting/notification (the legacy `StudentAlerts` workflow) is intentionally **out of scope**
  for the three capabilities; chronic status is reported on demand. A domain event is the
  natural extension point.

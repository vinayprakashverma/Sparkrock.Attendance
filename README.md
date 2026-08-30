# Sparkrock Attendance API

A clean **.NET 8** Web API for student attendance, built from scratch for the AI-Enabled .NET
Chief Architect assessment. It is **not** a port of the legacy VB6 / stored-procedure
application under `Sparkrock-Attendance/Sparkrock-Attendance/Legacy/` — that code was used only
to recover business rules (see [`docs/legacy-analysis.md`](docs/legacy-analysis.md)).

## Capabilities

| # | Capability | Endpoint |
|---|---|---|
| 1 | Save daily attendance for a set of students | `POST /api/v1/schools/{schoolId}/attendance/daily` |
| 2 | Retrieve a student's attendance history | `GET /api/v1/students/{studentId}/attendance/history` |
| 3 | Chronic absenteeism status for a student | `GET /api/v1/students/{studentId}/attendance/chronic-absence` |

## Solution layout

```
src/
  Sparkrock.Attendance.Domain          # entities, value objects, domain services — no frameworks
  Sparkrock.Attendance.Application     # CQRS use cases, validation, ports (repos/UoW/clock/user)
  Sparkrock.Attendance.Infrastructure  # EF Core (SQL Server), repositories, migrations, seeding
  Sparkrock.Attendance.Api             # controllers, auth, problem-details, versioning, DI root
tests/
  *.Domain.UnitTests                   # business-rule unit tests
  *.Application.UnitTests              # handler + validator tests (real SQLite, faked identity/clock)
  *.Api.IntegrationTests               # all 3 endpoints end-to-end via WebApplicationFactory
docs/
  legacy-analysis.md                   # business understanding extracted from the legacy code
  adr/                                 # architecture decision records
```

Dependencies point inward only (`Api → Infrastructure → Application → Domain`). See
[ADR 0001](docs/adr/0001-clean-architecture.md).

## Running it

### Prerequisites
- .NET SDK 8+ (`global.json` pins ≥ 8.0.100, rolls forward across majors)
- SQL Server — LocalDB, or `docker compose up -d sql` (see `docker-compose.yml`)

### Local (Development)
```bash
dotnet run --project src/Sparkrock.Attendance.Api
```
In Development the app **applies migrations and seeds a demo school + roster** on start-up,
serves Swagger at `/swagger`, and exposes `POST /dev/token` to mint a bearer token:

```bash
# get a token scoped to the demo school
curl -s -X POST http://localhost:5141/dev/token -H 'Content-Type: application/json' -d '{
  "userId": "teacher@demo",
  "scope": "attendance:read attendance:write",
  "schoolIds": ["5c8000cf-0000-0000-0000-00000000da01"]
}'
```
`src/Sparkrock.Attendance.Api/Sparkrock.Attendance.Api.http` has ready-to-run requests for all
three capabilities.

### Tests
```bash
dotnet test
```

### ⚠️ Smart App Control on this authoring machine

The machine this was written on runs **Windows Smart App Control in enforce mode**, which blocks
the CLR from loading freshly-built unsigned assemblies. `dotnet build`/`restore` work;
**`dotnet run`, `dotnet test`, and `dotnet ef` fail** with `0x800711C7`. Consequences and the
options for running locally (turn SAC off — one-way; or use a container/WSL/CI) are in
[ADR 0007](docs/adr/0007-tooling-constraints.md). The `InitialCreate` migration is hand-authored
to match the model; **CI (`.github/workflows/ci.yml`, Ubuntu) is the authoritative build+test
gate** and also verifies the EF model snapshot is in sync.

## Configuration

| Section | Key | Default | Meaning |
|---|---|---|---|
| `ConnectionStrings` | `AttendanceDb` | LocalDB | SQL Server connection string |
| `Persistence` | `MigrateOnStartup` / `SeedDemoData` | `false` (`true` in Dev) | start-up DB behaviour |
| `Attendance` | `MaxBackdateDays` | `30` | reject attendance older than this |
| `Attendance` | `AllowFutureDates` | `false` | reject future-dated attendance |
| `Attendance` | `MaxEntriesPerRequest` | `500` | payload cap for a save |
| `Attendance` | `MaxHistoryRangeDays` | `400` | cap for an explicit history range |
| `Attendance` | `OperatingTimeZone` | server local | zone used to evaluate "today" |
| `Jwt` | `Authority` / `Audience` / `Issuer` | — | OIDC validation (non-dev) |
| `Jwt` | `SigningKey` | — | **dev only** symmetric key; use user-secrets/env |

## Key design decisions

- **Chronic absenteeism computed on read**, not stored — one grouped query + a swappable
  `IChronicAbsenceCalculator`. Preserves the legacy count-based, `>=`, default-10 rule.
  [ADR 0002](docs/adr/0002-chronic-absence-computed-on-read.md)
- **`SchoolYear` value object** centralises the September-boundary rule (configurable per school).
  [ADR 0003](docs/adr/0003-school-year-value-object.md)
- **Atomic batch upsert** with a unique `(StudentId, Date)` index, one transaction, optimistic
  concurrency, and a **deliberate** code-semantics snapshot on each record.
  [ADR 0004](docs/adr/0004-attendance-write-model.md)
- **AuthN/AuthZ + school scoping** on every handler; parameterised data access; rate limiting;
  RFC 7807 problem responses. [ADR 0005](docs/adr/0005-security-and-school-scoping.md)
- **EF Core 8 + SQL Server + code-first migrations**; SQLite in tests.
  [ADR 0006](docs/adr/0006-persistence-choices.md)

## The legacy project

`Sparkrock-Attendance/` (the original .NET template + `Legacy/` folder) and its
`Sparkrock-Attendance.sln` are left **untouched**. This solution (`Sparkrock.Attendance.sln`)
lives alongside it; `Directory.Build.props` / `Directory.Packages.props` are guarded so they do
not affect the legacy project's build.

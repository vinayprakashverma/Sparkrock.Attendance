# ADR 0001 — Clean Architecture with four projects

**Status:** Accepted · **Date:** 2026-08-30

## Context

The assessment asks for a clean .NET 8 Web API built from scratch, not a port of the legacy
VB6 + stored-procedure application. The three capabilities (save daily attendance, retrieve a
student's history, return chronic-absenteeism status) are small in surface area but carry real
business rules (school-year boundaries, chronic-absence thresholds, snapshotting) that must be
testable in isolation and must not leak into the transport or persistence layers.

## Decision

Four production projects with dependencies pointing inward only:

| Project | Responsibility | Depends on |
|---|---|---|
| `Domain` | Entities, value objects, domain services, invariants. No framework references. | — |
| `Application` | Use cases (CQRS commands/queries + handlers), validation, ports (repository/UoW/clock/user interfaces). | Domain |
| `Infrastructure` | EF Core persistence, repository/UoW implementations, clock, seeding, migrations. | Application, Domain |
| `Api` | HTTP surface: controllers, auth, problem-details, versioning, composition root. | Application, Infrastructure |

Cross-cutting concerns are ports defined in `Application` (`ICurrentUser`, `IDateTimeProvider`,
`IUnitOfWork`, the repository interfaces) and implemented in `Infrastructure`/`Api`.

CQRS is hand-rolled (`IRequest<T>`, `IRequestHandler<,>`, a ~30-line `RequestDispatcher` that
also runs FluentValidation) rather than taking a dependency on MediatR, whose recent versions
carry commercial-licensing constraints.

## Consequences

- Business rules are unit-testable with no database or HTTP host.
- Swapping SQL Server for another store, or controllers for minimal APIs, touches one project.
- More projects and ceremony than a single-project API; justified by the architect-role brief
  and by the rule density around chronic absence.
- The dispatcher uses light reflection/`dynamic`; acceptable for the request volume, and it
  keeps controllers decoupled from concrete handlers.

# ADR 0003 — School year as a domain value object

**Status:** Accepted · **Date:** 2026-08-30

## Context

The legacy code re-derived the school year inline in at least four places
(`MONTH(date) >= 9 ? ...`), stored it as free text (`VARCHAR(9)`) on the summary table, and
used a non-sargable `CASE` expression in query predicates. The September boundary was hard-coded.

## Decision

`SchoolYear` is a `readonly record struct` in `Domain.SchoolCalendar`:

- `SchoolYear.Containing(date, startMonth = 9)` and `FromStartYear` / `Parse` / `TryParse`.
- Exposes `StartDate` / `EndDate` (an inclusive `DateOnly` range), `Label` (`"2025-2026"`),
  `Contains(date)`.
- The rollover month is configurable per school (`School.SchoolYearStartMonth`), defaulting to
  September to match legacy behaviour.

Queries filter attendance by the `StartDate`/`EndDate` **range** (sargable, index-friendly)
instead of computing a school-year string per row.

## Consequences

- One implementation of the boundary rule; changing it is a one-line change.
- District/school variation in term structure is supported without schema or query changes.
- The label is derived, never stored, so it can never disagree with the dates.

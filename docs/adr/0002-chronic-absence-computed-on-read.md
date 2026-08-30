# ADR 0002 — Chronic absenteeism is computed on read, not stored

**Status:** Accepted · **Date:** 2026-08-30

## Context

The legacy system maintained a `StudentAttendanceSummary` table (`TotalAbsences` per student
per school year) that the save proc recomputed **inside a per-row cursor** on every submission,
plus a second, independent chronic-absence computation in the read proc. This produced:

- lost updates / drift between the summary and the underlying rows (no transaction, no locking);
- two divergent definitions of "chronically absent" that could disagree at a point in time;
- a unique key of `(StudentId, SchoolYear)` that ignored `SchoolId`.

## Decision

There is **no stored summary**. `GetChronicAbsenceStatus` computes the answer on demand:

1. `IAttendanceRecordRepository.GetAbsenceTallyAsync` issues a few **indexed `COUNT` queries**
   (excused / unexcused / recorded days) for the student within the school-year date range — the
   counts are computed in the database, never by loading rows.
2. `IChronicAbsenceCalculator` (domain service) applies the school's `ChronicAbsencePolicy`.

The calculator is an interface with one implementation today (`ThresholdChronicAbsenceCalculator`,
count-based, `>=` threshold, default 10 — preserving legacy semantics). A percentage-of-enrolled-
days policy can be added without changing callers.

## Consequences

- One source of truth; no drift, no reconciliation job, no cursor.
- Read cost is a single indexed aggregate query (`IX_StudentAttendance_StudentId_Date`), which is
  cheap at classroom/school scale.
- If very large districts later need sub-millisecond reads, a materialised projection can be added
  behind the same `IChronicAbsenceCalculator` seam and rebuilt from events — but it is not
  needed for the required capabilities.

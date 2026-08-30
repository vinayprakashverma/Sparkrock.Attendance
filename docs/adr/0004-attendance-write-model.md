# ADR 0004 — Attendance write model: atomic upsert, unique constraint, deliberate snapshot

**Status:** Accepted · **Date:** 2026-08-30

## Context

Legacy `sp_SaveDailyAttendance` shredded an XML blob, looped a cursor, and per row did a
check-then-insert with no transaction, no unique constraint, and a silent downgrade of unknown
codes to "present". It also copied `IsAbsent`/`IsExcused` onto each row as an accidental
side effect.

## Decision

1. **Aggregate** — `AttendanceRecord` is the write aggregate: one record per `(StudentId, Date)`,
   enforced by a **unique index** (`IX_StudentAttendance_StudentId_Date`).
2. **Atomic batch** — `SaveDailyAttendanceCommand` validates every entry (student exists / is
   active / belongs to the school; code is known and active; date within window; no duplicate
   students) and rejects the **whole** batch on any failure. Nothing is written partially.
3. **Upsert** — existing records for the day are loaded in one query and `Amend`ed in place;
   the rest are inserted. All inside one transaction via `IUnitOfWork.ExecuteInTransactionAsync`
   (which uses the provider execution strategy for transient-fault retries).
4. **Concurrency** — `AttendanceRecord.ConcurrencyToken` (a `Guid`, provider-agnostic, rotated
   on every write) is an optimistic-concurrency token. A unique-violation or token mismatch is
   translated by `UnitOfWork` into `ConcurrencyConflictException`; the handler retries once
   (re-reading state) and then surfaces `409 Conflict`.
5. **Deliberate snapshot** — the code's `IsAbsence`/`IsExcused` and short value are captured on
   the record at write time via `AttendanceClassification`. This is intentional (a later edit
   to a code's meaning must not rewrite a student's attendance history) and is documented, not
   an accident. Chronic-absence aggregation then needs no join to `AttendanceCodes`.
6. **Unknown codes are rejected** (`400`), never treated as present.

## Consequences

- Duplicate day-records are impossible at the database level.
- Callers get all-or-nothing semantics that are easy to reason about and safe to retry
  (idempotent: resubmitting the same day converges to the same state).
- Snapshotting means a code definition change is not retroactive; if a district ever needs
  retroactive re-classification it must be an explicit, audited operation.

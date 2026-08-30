# Legacy analysis — business understanding for the new API

Source: `Sparkrock-Attendance/Sparkrock-Attendance/Legacy/` (VB6 form `frmDailyAttendance.frm`,
`schema.sql`, `sp_SaveDailyAttendance.sql`, `sp_GetStudentAttendance.sql`). The legacy app is
treated as a **source of business rules only** — no implementation is ported.

Tables referenced by the procs but **not** in `schema.sql` (shape inferred): `Schools`
(`SchoolID`, `SchoolName`, `Active`, `AbsenceAlertThreshold`), `SchoolTerms`, `AttendanceSubmissionLog`.

---

## 1. Business capabilities found

| Capability | Legacy location | In new API? |
|---|---|---|
| Record daily attendance for a batch of students (one code per student/day) | `sp_SaveDailyAttendance` | **Yes — capability 1** |
| Upsert semantics: resubmitting a day overwrites that student's record | same | Yes (preserved) |
| Maintain a per-student/per-year absence aggregate | `StudentAttendanceSummary` | Replaced by on-read computation (ADR 0002) |
| Detect chronic absence, raise a once-per-year alert | save proc + `StudentAlerts` | Detection: yes. Alerting: out of scope |
| Retrieve a student's attendance for a school year + chronic flag | `sp_GetStudentAttendance` | **Yes — capabilities 2 & 3** |
| Audit each daily submission | `AttendanceSubmissionLog` | Preserved conceptually (audit columns + logging) |
| Roster load, grade pick-lists, Crystal report printing | VB form | Out of scope |

## 2. Domain concepts & entities

Student, School, Grade, **AttendanceCode** (`IsAbsent`/`IsExcused`/`IsActive`), **StudentAttendance**
(daily fact, with denormalised absence flags + `MinutesLate` + `Notes` + audit), SchoolTerm,
**SchoolYear** (derived, September boundary), StudentAttendanceSummary (cache), StudentAlert
(`CHRONIC_ABSENCE`), `AbsenceAlertThreshold` (per school, default 10), AttendanceSubmissionLog.

## 3. Data structures & relationships

- Student *N:1* School. StudentAttendance *N:1* Student / School / AttendanceCode (joined by
  **string `CodeValue`**, not an id) / *0..1* SchoolTerm.
- **No foreign keys, no indexes** declared anywhere.
- **No unique constraint** on `StudentAttendance(StudentID, AttendDate)` although all logic
  assumes one row per student/day.
- Summary unique key `(StudentID, SchoolYear)` — omits `SchoolID`.
- `IsAbsent`/`IsExcused` copied onto each attendance row from `AttendanceCodes` at write time.

## 4. Attendance business rules

1. School year = September boundary: `MONTH(date) >= 9` ⇒ `"YYYY-(YYYY+1)"`.
2. One record per student per day; a second submission updates it.
3. Default code when the grid cell is blank = `P` (applied in the VB form, not the DB).
4. **Unknown / unmatched code ⇒ silently treated as present** (`IsAbsent=0`).
5. `IsAbsent`/`IsExcused` are snapshotted from the code at save time.
6. `MinutesLate` defaults to 0; `Notes` ≤ 500 chars, non-Unicode.
7. `TermID` resolved from `SchoolTerms` by date range; may be NULL.
8. Summary `TotalAbsences` = count of `IsAbsent=1` rows for the student in the school year
   (excused and unexcused alike).
9. **Chronic absence** = `TotalAbsences >= AbsenceAlertThreshold`; threshold defaults to **10**
   when the school's value is NULL. Comparison is `>=`.
10. One open `CHRONIC_ABSENCE` alert per student per school year (no duplicate while unresolved).
11. Every batch save writes one `AttendanceSubmissionLog` row. Actor = `SYSTEM_USER`.

## 5. How attendance is recorded (legacy)

VB form builds `<attendance><r sid= code= min= note=/></attendance>` and calls
`sp_SaveDailyAttendance @SchoolID, @AttendDate, @AttendanceXML`. The proc shreds the XML,
resolves the term, then **cursors row-by-row**: look up code flags → check-then-INSERT/UPDATE →
**full `COUNT(*)` recount** of the student's yearly absences → upsert summary → check threshold
→ maybe insert alert. No transaction wraps any of it. (Line 83 calls an undefined
`SchoolYear(@AttendDate)` — a latent bug: the recount is not actually constrained by year.)

## 6. How history is retrieved (legacy)

`sp_GetStudentAttendance(@StudentID, @SchoolYear = NULL)` → if NULL, compute current school year
from `GETDATE()`. **Result set 1**: the student's rows for that year (year computed inline in a
non-sargable `CASE`), joined for code description + term name, ordered `AttendDate DESC`.
**Result set 2**: summary row + threshold + `IsChronicallyAbsent = TotalAbsences >= ISNULL(threshold,10)`.
Filters by `StudentID` only — not `SchoolID`. School-year granularity only; no arbitrary range.

## 7. Chronic-absence rules

Absolute **count** (not a percentage of enrolled days), per-school configurable threshold,
default 10, counting **all** absences. Computed in **two** places (save proc + read proc) as
independent expressions that can drift. Status is per student-year and "latches" via an
unresolved alert.

## 8. Validation rules

Legacy has effectively none server-side beyond column types/NOT NULLs. No check that the
student exists / is active / belongs to the school; no date sanity (future, school day, term);
no code validation (unknown ⇒ present); no `MinutesLate` range; no dedupe of students in a
payload; XML/SQL injection open throughout the VB layer.

## 9. Data-integrity concerns

No FKs; no unique constraint on `(StudentID, AttendDate)`; summary key omits `SchoolID`; the
summary cache drifts from source rows; snapshot flags go stale if a code changes; school year
stored as text in one place and derived inline elsewhere; `SchoolYear(@AttendDate)` dependency;
no delete/audit-of-delete path; alerts never auto-resolve.

## 10. Security concerns

No authZ at all; shared `SYSTEM_USER` identity; pervasive SQL string-concatenation and XML
injection; plaintext OLEDB connection via `config.ini`; unbounded `NVARCHAR(MAX)` payload; no
rate limiting; student PII (names, DOB, notes) unprotected.

## 11. Performance concerns

Row-by-row cursor with a **full absence recount per row**; no indexes; non-sargable school-year
`CASE` in `WHERE`; whole roster loaded into the client grid.

## 12. Concurrency concerns

No transaction (partial writes on mid-cursor failure); check-then-insert races → duplicate rows;
summary read-modify-write with no locking → lost updates; alert existence-check race → duplicate
alerts; no optimistic concurrency on edits; save-time vs read-time chronic computations disagree.

## 13. Ambiguous / missing requirements

Scope of "a set of students"; upsert vs append; day-level vs per-period; the real code set;
behaviour on missing code; fixed vs configurable school-year boundary; count vs percentage
chronic definition; excused vs unexcused treatment; history range semantics; student transfers /
multi-school; term-required-on-save; who may read/write; back/future-dating limits; school-
calendar (weekend/holiday) handling; whether the API also raises alerts; idempotency; timezone
for "today"; `MinutesLate` semantics.

## 14. Recommended assumptions (as implemented)

| # | Assumption | Where enforced |
|---|---|---|
| 1 | Save payload = explicit `{studentId, code, minutesLate?, note?}` list + date + schoolId | `SaveDailyAttendanceCommand` |
| 2 | Save is an idempotent **upsert** keyed by `(student, date)`; batch is **atomic** | handler + unique index |
| 3 | Day-level only; `minutesLate` is an optional modifier | domain |
| 4 | Codes are configurable reference data; **unknown/inactive codes are rejected** | handler → 400 |
| 5 | A code is **required** per student; no implicit "present" | validator |
| 6 | September boundary kept but **configurable** per school | `School.SchoolYearStartMonth` |
| 7 | Chronic = count-based, `>=`, threshold default 10, all absences counted | `ThresholdChronicAbsenceCalculator` |
| 8 | v1 counts all absences; response also exposes excused/unexcused split | response DTO |
| 9 | History defaults to current school year; explicit year **or** `from`/`to` range allowed | handler + validator |
| 10 | Attendance & reads are scoped to `(student, school)` | authz checks |
| 11 | Term is optional/derived; not required to save | model (no term on `AttendanceRecord`) |
| 12 | Authenticated staff; teachers scoped to their school(s); actor from token | `ICurrentUser` |
| 13 | Future dates rejected; back-dating allowed within `MaxBackdateDays` (30) | validator |
| 14 | No school-calendar validation in v1 | — (documented) |
| 15 | API **reports** chronic status; raising/persisting alerts is out of scope | — |
| 16 | Batch save is idempotent | handler (Amend converges) |
| 17 | Attendance date is a caller-supplied `DateOnly`; "today" uses `OperatingTimeZone` | `IDateTimeProvider` |
| 18 | `MinutesLate` valid on any non-absence code; rejected on an absence | domain invariant |

## 15. Legacy behaviour preserved conceptually

One authoritative record per student per day; configurable codes carrying `IsAbsence`/`IsExcused`;
September school-year with per-school threshold; chronic = yearly absence count ≥ threshold,
default 10, exposing count + threshold + boolean; a fast per-year absence aggregate (as an
on-read projection); audit of who recorded/modified and when; a submission audit trail (logging);
optional note + minutes-late; chronic status is a per-student-year determination that should not
flap.

## 16. Legacy details deliberately NOT carried forward

VB6 / MSFlexGrid / ADODB / OLEDB / Crystal / `config.ini`; the XML-blob save parameter; the
T-SQL cursor + per-row recompute; stored procedures as the business-logic home; multiple untyped
result sets; code lookup by magic string; silent downgrade of unknown codes; **accidental**
denormalisation of absence flags (kept, but as a deliberate, documented snapshot — ADR 0004);
`SYSTEM_USER` as identity; no transactions / check-then-act / missing constraints; summary keyed
without `SchoolId`; non-sargable inline school-year `CASE`; the `SchoolYear()` function
dependency; two divergent chronic computations; string-concatenation SQL; save method doing
everything inline (write + summarise + alert + log); non-Unicode text columns; `Grade` as a
free-text identity; reporting embedded in the data-entry path; school-calendar ignorance baked
in as "correct".

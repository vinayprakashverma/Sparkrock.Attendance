# ADR 0007 — Build-environment constraint: Smart App Control

**Status:** Accepted (workaround) · **Date:** 2026-08-30

## Context

The machine this solution was authored on runs **Windows Smart App Control in enforce mode**
(`HKLM\SYSTEM\CurrentControlSet\Control\CI\Policy\VerifiedAndReputablePolicyState = 1`). SAC
blocks the CLR from loading freshly-compiled, unsigned assemblies, so on this machine:

- `dotnet build` / `dotnet restore` — **work** (compilation does not load the output).
- `dotnet run`, `dotnet test`, `dotnet ef …` — **fail** with
  `FileLoadException … An Application Control policy has blocked this file. (0x800711C7)`.

## Decision

1. The **EF migration** (`20260830000000_InitialCreate` + `AttendanceModelBuilder` shared model
   + `ApplicationDbContextModelSnapshot`) is **hand-authored** to match the model exactly, in
   the same shape `dotnet ef` would emit. `AttendanceModelBuilder.Build` is the single model
   definition shared by the migration's target model and the snapshot so they cannot drift.
2. **CI** (`.github/workflows/ci.yml`, Ubuntu — no SAC) is the authoritative gate: it restores,
   builds Release, runs **all** test projects, and runs
   `dotnet ef migrations has-pending-model-changes` to prove the snapshot matches the model.
3. Running locally on Windows requires one of:
   - turning Smart App Control **off** (Settings → Privacy & security → Windows Security →
     App & browser control → Smart App Control). **This is a one-way switch** — re-enabling it
     needs a Windows reset. It is Microsoft's recommended setting for developer machines.
   - building/testing in a container, WSL, or a CI/dev box without SAC.

## Consequences

- The code is verified by compilation locally and by full build+test in CI.
- If `dotnet ef migrations add <Next>` is later run on a SAC-free machine and reports a diff
  against the hand-authored snapshot, regenerate the snapshot from that run — the migration
  scripts themselves are correct.

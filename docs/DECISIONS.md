# Decisions

Records the outcome of every scenario gate and spike (Roadmap sections 1.1 item 5, and 6). One entry per decision, newest first.

Format: `## <date> - <Scenario ID>: <short title>`, then what was tried, the result, and the decision taken.

## 2026-10-07 - SOL-1 (Scenario 1): architecture guard check

Git is not yet initialized, so the roadmap's "push a throwaway branch" check was done locally instead: ran `dotnet add src/Drona.Core reference src/Drona.Windows.Interop` directly. Result: the .NET SDK refused outright ("incompatible targeted frameworks between the two projects", `net10.0` vs `net10.0-windows`) before even writing the csproj. This is a real, build-time-enforced guard, on top of the `NetArchTest`-based `DependencyRules` test in `Drona.Architecture.Tests` (which passes against the current, clean dependency graph). Decision: both layers are in place; no further action needed for Scenario 1. Re-run the actual throwaway-branch-in-CI version of this check once git/GitHub Actions exist.

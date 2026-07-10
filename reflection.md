# Reflection

This submission hasn't been through the agentic evaluator yet, so this isn't a
"what the evaluator flagged" retro in the literal sense the brief describes —
it's a self-assessment against the same 8 dimensions, written honestly about
gaps, plus what to do once real evaluator feedback exists.

**Update:** the API, frontend, and test suite have all since been run end to
end on a real machine (not just the sandbox this was built in) — the API
returns correct results for every fixture scenario when hit from a browser,
the Angular frontend loads and calls it successfully, and `dotnet test`
reports **29/29 passing**. The sections below have been updated to reflect
that; anywhere still marked as unverified genuinely hasn't been checked yet.

## Self-assessment against the 8 dimensions

**Analyze — likely pass.** Assumptions are stated explicitly in `spec.md` §8
and repeated in the README, before/alongside the code that depends on them
(the 15-minute threshold, the AeroTrack tie-break, provider-failure handling,
date-independent fixtures).

**Architect — likely pass.** `Program.cs` depends only on
`FlightStatusService`, which depends only on `IEnumerable<IFlightStatusProvider>`.
Both stubs are registered via `AddSingleton<IFlightStatusProvider, ...>()`; no
concrete provider type is referenced outside `Program.cs`'s DI registration and
the providers' own files.

**Design — should pass on the timestamp check.** `spec.md` was written and
committed as the *first* commit, before any `.cs` or `.ts` file. `git log`
confirms this ordering.

**Develop — pass.** The API builds and runs, and every fixture scenario in
`spec.md` §6 was verified two ways: first by starting the server in the
sandbox and hitting it with `curl`, then again on a normal Windows machine via
the browser (`AT101` correctly returned `Delayed`/AeroTrack with terminal,
gate, and delay reason populated). The frontend builds (`ng build`) and was
confirmed working end-to-end against the live API on that same machine.

**Test — pass, verified.** The test *code* covers the status-mapping tables,
the tie-break rule, both directions of the later-timestamp rule, all four
response combinations (both/one/neither respond, one/both throw), and message
content — `AeroTrackProviderTests`, `QuickFlightProviderTests`,
`FlightStatusServiceSelectionTests`, and `FlightStatusServiceTests`. This was
written and logic-checked in a sandboxed dev environment with no access to
`nuget.org`, so `dotnet test` couldn't be run there. It has since been run for
real, on a normal machine with standard internet access:

```
Passed!  - Failed: 0, Passed: 29, Skipped: 0, Total: 29, Duration: 17 ms
```

All 29 tests pass. The earlier caveat about "logic verified via a disposable
harness, not an actual xUnit run" no longer applies — this is now a real,
independently confirmed green test suite.

**Deploy — pass.** Fresh-clone instructions are in the README (`dotnet run`
for the API, `npm install && npx ng serve` for the frontend). These were
confirmed working on a real Windows machine following the README exactly,
including the one setup step it calls out: deleting the repo-root
`NuGet.config` (which had cleared all package sources to work around the dev
sandbox's lack of `nuget.org` access) before running `dotnet restore`. Once
that step is done, `dotnet restore`, `dotnet run`, and `dotnet test` all work
as expected.

**Operate — likely pass.** `FlightStatusService` catches provider exceptions,
logs them with provider name + flight number via `ILogger`, and never lets a
single provider's failure become a 500 — verified with the `ER500` fixture
(AeroTrack throws, QuickFlight still answers) and with a both-throw case in
the tests. Logging is structured (`ILogger` with named parameters), not string
concatenation.

**Document — pass.** `README.md`, `spec.md`, `prompts.md`, and this file are
all present. Commit messages describe what changed and why, not just "wip".

## Known gaps / what I'd do differently with more time

1. **No integration/end-to-end test hitting the actual HTTP endpoint.** All
   backend tests exercise `FlightStatusService`/providers directly; none spin
   up `WebApplicationFactory<Program>` and hit `/flights/status` over HTTP.
   `Program.cs` already exposes `public partial class Program {}` for this,
   but I didn't write the test — it would need `Microsoft.AspNetCore.Mvc.Testing`,
   another package. Worth adding as a follow-up.
2. **No frontend unit tests beyond the default `App` spec.** I fixed the
   default spec so it doesn't fail against the real app content, but I didn't
   write dedicated specs for `SearchFormComponent` (validation logic) or
   `ResultCardComponent` (colour-class mapping, conditional AeroTrack fields).
   The brief's "Test" dimension is scoped to backend normalisation/selection
   logic specifically, so I prioritized that, but frontend coverage is a real
   gap for a "production" submission.
3. **CORS is wide open** (`AllowAnyOrigin`) for local-dev convenience. Fine
   for this challenge; would need tightening for any real deployment.
4. **The 15-minute-threshold assumption is a real design decision, not a
   formality.** I assumed providers pre-decide status and the API trusts
   their label rather than recomputing from actual-vs-scheduled timestamps.
   A stricter reading of the brief could argue the API itself should apply
   the 15-minute rule client-side. I chose the simpler interpretation and
   said so in `spec.md` §8 rather than silently picking one — but if the
   evaluator disagrees, this is the first place to revisit.

## Once real evaluator feedback exists

Replace this section with: what the evaluator actually flagged per dimension,
what was fixed in response, and what (if anything) was deliberately left as a
known limitation with reasoning. That's the version of this file the brief
originally asked for — this current version is a pre-submission self-check in
its place.

# Reflection

This submission hasn't been through the agentic evaluator yet, so this isn't a
"what the evaluator flagged" retro in the literal sense the brief describes —
it's a self-assessment against the same 8 dimensions, written honestly about
gaps, plus what to do once real evaluator feedback exists.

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

**Develop — pass, but with an asterisk.** The API builds and runs, and every
fixture scenario in `spec.md` §6 was verified by actually starting the server
and hitting it with `curl` (not just read through). The frontend builds
(`ng build`) and was run end-to-end against a live API instance. The asterisk:
this was all done in a sandboxed environment with no access to `nuget.org` or
`fonts.googleapis.com`, so two things needed environment-specific
workarounds (documented in README "What to do manually") — a cleared
`NuGet.config` and a disabled font-inlining build step. Neither affects
correctness, but both need re-checking on a normal machine.

**Test — partial, honestly.** The test *code* is real and, I believe,
correct — `AeroTrackProviderTests`, `QuickFlightProviderTests`,
`FlightStatusServiceSelectionTests`, and `FlightStatusServiceTests` cover the
status-mapping tables, the tie-break rule, both directions of the
later-timestamp rule, all four response combinations (both/one/neither
respond, one/both throw), and message content. But `dotnet test` itself was
never run against this code, because the sandbox can't restore `xunit`,
`Microsoft.NET.Test.Sdk`, or `coverlet.collector` from `nuget.org` (confirmed
via `curl -I` returning `403 host_not_allowed`, not a transient failure). What
I did instead: wrote a disposable console harness that referenced the real
`FlightStatus.Api` project and re-implemented the same 17 assertions with
plain `if`/`Console.WriteLine` checks, ran it, got 17/17 passes, then deleted
it. That's a reasonable substitute for "is the logic correct" but it is *not*
the same as a green `dotnet test` run, and I don't want to overstate it. This
is the single most important manual step before treating this submission as
done — see README "What to do manually," item 1.

**Deploy — should pass, with the same asterisk as Develop.** Fresh-clone
instructions are in the README (`dotnet run` for the API, `npm install && npx
ng serve` for the frontend). Both were actually exercised from a clean state
in this environment. The one thing a reviewer on a normal machine needs to do
differently: delete/edit the repo-root `NuGet.config` before running
`FlightStatus.Tests`, since it currently clears all package sources (which was
necessary here, but would block a normal `dotnet restore` elsewhere).

**Operate — likely pass.** `FlightStatusService` catches provider exceptions,
logs them with provider name + flight number via `ILogger`, and never lets a
single provider's failure become a 500 — verified with the `ER500` fixture
(AeroTrack throws, QuickFlight still answers) and with a both-throw case in
the tests. Logging is structured (`ILogger` with named parameters), not string
concatenation.

**Document — pass.** `README.md`, `spec.md`, `prompts.md`, and this file are
all present. Commit messages describe what changed and why, not just "wip".

## Known gaps / what I'd do differently with more time

1. **No real `dotnet test` run.** Covered above — this is the biggest open
   item and needs to happen on a machine with normal internet access before
   this submission should be considered verified rather than "should work."
2. **No integration/end-to-end test hitting the actual HTTP endpoint.** All
   backend tests exercise `FlightStatusService`/providers directly; none spin
   up `WebApplicationFactory<Program>` and hit `/flights/status` over HTTP.
   `Program.cs` already exposes `public partial class Program {}` for this,
   but I didn't write the test, partly because it would need
   `Microsoft.AspNetCore.Mvc.Testing` — another package that would need real
   NuGet access to restore and verify. Worth adding once `dotnet test` is
   confirmed working.
3. **No frontend unit tests beyond the default `App` spec.** I fixed the
   default spec so it doesn't fail against the real app content, but I didn't
   write dedicated specs for `SearchFormComponent` (validation logic) or
   `ResultCardComponent` (colour-class mapping, conditional AeroTrack fields).
   The brief's "Test" dimension is scoped to backend normalisation/selection
   logic specifically, so I prioritized that, but frontend coverage is a real
   gap for a "production" submission.
4. **CORS is wide open** (`AllowAnyOrigin`) for local-dev convenience. Fine
   for this challenge; would need tightening for any real deployment.
5. **The 15-minute-threshold assumption is a real design decision, not a
   formality.** I assumed providers pre-decide status and the API trusts
   their label rather than recomputing from actual-vs-scheduled timestamps.
   A stricter reading of the brief could argue the API itself should apply
   the 15-minute rule client-side. I chose the simpler interpretation and
   said so in `spec.md` §8 rather than silently picking one — but if the
   evaluator disagrees, this is the first place to revisit.
6. **Sandbox-specific workarounds need a second look on a real machine.**
   The cleared `NuGet.config` and disabled font-inlining step were both
   necessary responses to this specific build environment's network
   restrictions, not decisions I'd make in a normal dev setup. Both are
   documented and reversible (README "What to do manually," items 1–2).

## Once real evaluator feedback exists

Replace this section with: what the evaluator actually flagged per dimension,
what was fixed in response, and what (if anything) was deliberately left as a
known limitation with reasoning. That's the version of this file the brief
originally asked for — this current version is a pre-submission self-check in
its place.

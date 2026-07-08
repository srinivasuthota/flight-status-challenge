# Prompts

AI assistance (Claude, acting in a Copilot-like role) was used throughout this
submission — for analysis, code generation, and documentation. This log
captures the significant prompts and what was accepted, adjusted, or verified
independently.

---

### 1. Requirement breakdown
**Prompt:** "explain the requirement" (after uploading the challenge PDF).
**Used for:** Turning the PDF brief into a structured summary (scenario,
providers, unified status enum, selection rule, functional scope, 8 evaluator
dimensions, submission structure, ground rules).
**Accepted:** As-is, used to drive the plan for what to build in what order.

### 2. spec.md generation
**Prompt:** "ok" (confirming "continue the development", starting with `spec.md`
since it needs to be committed first).
**Used for:** Drafting the full data model (`FlightStatusCode`,
`FlightStatusResult`, `ProviderReading`, provider-internal raw shapes), the
`IFlightStatusProvider` interface, status mapping tables for both providers,
the provider-selection algorithm, the API contract with example JSON, a
deterministic 6-flight-number fixture matrix, and the TypeScript mirror model.
**Adjusted:**
- Added an explicit tie-break rule (AeroTrack wins on equal `lastUpdatedUtc`)
  that the brief didn't specify but the selection logic needed to be
  deterministic.
- Added the `ER500` fixture (a provider throwing) specifically so the
  "graceful failure handling" requirement (Operate dimension) had a concrete
  test case, not just the "neither responds" case already in the brief.
- Explicitly wrote down the 15-minute-threshold assumption (§8) rather than
  silently deciding it — this was a genuine ambiguity in the brief (does the
  API recompute status from timestamps, or trust the provider's label?).

### 3. Backend implementation
**Prompt:** "continue the development" (after spec.md was committed).
**Used for:** Generating `FlightStatus.Api` — models, `IFlightStatusProvider`,
`AeroTrackProvider`/`QuickFlightProvider` stubs, `FlightStatusService`
(selection + orchestration + logging), and `Program.cs` (DI wiring, CORS,
validation, the minimal API endpoint).
**Adjusted / self-corrected during the session:**
- Discovered the sandbox has no network access to `nuget.org`. Rewrote the
  approach to avoid any NuGet `PackageReference` in `FlightStatus.Api` (no
  Swashbuckle/OpenAPI package), so the API could actually build and run in
  this environment using only the built-in ASP.NET Core shared framework.
  This is called out in `NuGet.config` and `reflection.md`.
- Initial build serialized `FlightStatusCode` as an integer in JSON, which
  didn't match the string-valued contract in `spec.md` §5 (`"status":
  "Delayed"`). Caught this by actually running the API and reading the raw
  response, then added `JsonStringEnumConverter`.
- Verified correctness by actually running `dotnet run` and `curl`-ing all 6
  fixture scenarios plus the 400-validation cases, rather than trusting the
  code to be right by inspection.

### 4. Test suite
**Prompt:** implicit continuation of "continue the development" into
`FlightStatus.Tests`.
**Used for:** Generating `AeroTrackProviderTests`, `QuickFlightProviderTests`
(status-mapping coverage), `FlightStatusServiceSelectionTests` (isolated
selection-rule coverage: no readings / one reading / later-timestamp-wins in
both directions / tie-break), and `FlightStatusServiceTests` (end-to-end via a
hand-written `FakeProvider` test double: both/one/neither respond, one/both
throw, message content per status).
**Adjusted:**
- Made `FlightStatusService.SelectReading` `internal` + added
  `[InternalsVisibleTo("FlightStatus.Tests")]` so the selection rule could be
  unit-tested in isolation, not just indirectly through the full service.
- Because `dotnet test` couldn't actually run here (same `nuget.org`
  restriction), built a disposable console harness referencing the real
  `FlightStatus.Api` project and reproduced the same 17 assertions with plain
  boolean checks instead of xUnit attributes, ran it, confirmed all 17 pass,
  then deleted the harness. This wasn't a substitute for real `dotnet test` —
  it was a sanity check to avoid shipping test code that looks right but
  hasn't been executed at all. See `reflection.md` for why this matters and
  what still needs to happen manually.

### 5. Frontend implementation
**Prompt:** continuation of "continue the development" into
`flight-status-ui`.
**Used for:** Scaffolding the Angular standalone app, then generating
`SearchFormComponent`, `ResultCardComponent`, `FlightStatusApiService`, the
root `App` component (loading/result/error state), and the visual design
(dark "ops console" / departure-board-inspired theme, split-flap-style status
tile, colour coding per the brief).
**Adjusted:**
- First `ng build` attempt failed because Angular's production font-inlining
  step tries to fetch `fonts.googleapis.com` at build time, which the sandbox
  also blocks. Disabled `optimization.fonts` in `angular.json` for this
  environment and documented in the README that it should be safe to
  re-enable on a machine with normal internet access.
- Fixed the default `app.spec.ts` (still asserted on the Angular CLI's
  placeholder "Hello, flight-status-ui" heading) to check for real app
  content and to provide `HttpClient`/`HttpClientTesting`, since `App` now
  injects `FlightStatusApiService`.
- Verified by actually running `dotnet run` (API) and `ng serve` (frontend)
  together and confirming the app loads and successfully calls the live API,
  not just that the build compiles.

### 6. Documentation (this file, README.md, reflection.md)
**Prompt:** "give what mentioned in the case study and suggest what i need to
do manually."
**Used for:** Assembling the remaining required submission files and writing
an explicit, itemized list of what requires the person's own machine/judgment
(running `dotnet test` for real, re-enabling font inlining, renaming the
placeholder submission folder, tightening CORS, confirming commit order after
any git history changes, and reviewing this reflection once real evaluator
feedback exists).
**Accepted:** As the closing structure for the submission; not further
adjusted.

---

## What was *not* just accepted blindly

- Every backend claim of correctness was checked by actually running the code
  (curl against a live `dotnet run` instance) rather than trusting generated
  code by inspection.
- The NuGet/network limitation was investigated directly (`curl -I
  https://api.nuget.org/...`, checking the proxy's `x-deny-reason` header)
  rather than assumed, before deciding how to work around it.
- Test logic was independently re-executed via a throwaway harness before
  being called "done," specifically because `dotnet test` itself couldn't run
  in this environment and shipping unexecuted test code without saying so
  would have been misleading.

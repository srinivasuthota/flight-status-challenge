# Flight Status — SkyRoute

A support-agent tool that looks up a flight by number + date, queries two flight
data providers (stubbed), normalises their responses into one unified status
model, and displays the result.

See `spec.md` for the full data model, provider abstraction, and normalisation
rules — that file was written and committed **before** any implementation code.

## Architecture at a glance

```
flight-status-ui (Angular)  --HTTP-->  FlightStatus.Api (.NET Minimal API)
                                              |
                                    FlightStatusService
                                    (selection + orchestration)
                                              |
                                 IFlightStatusProvider (DI)
                                    /                    \
                          AeroTrackProvider        QuickFlightProvider
                          (verbose stub)              (minimal stub)
```

- The endpoint depends only on `FlightStatusService`, which depends only on
  `IFlightStatusProvider` — it never references `AeroTrackProvider` or
  `QuickFlightProvider` directly. Both are registered via DI in `Program.cs`.
- Each provider owns its own raw response shape internally and returns a
  common `ProviderReading` once normalised — the selection logic never sees
  provider-specific fields.
- Provider failures (simulated outages) are caught and logged in
  `FlightStatusService`, not thrown to the caller.

## Repo layout

```
spec.md                  # data model + interfaces, written first
FlightStatus.Api/        # .NET 8 Minimal API
FlightStatus.Tests/      # xUnit tests (see note below on running them)
flight-status-ui/        # Angular 21 standalone app
prompts.md               # AI prompt log
reflection.md            # retro on evaluator feedback / limitations
```

## Prerequisites

- .NET 8 SDK
- Node.js 20+ and npm
- Angular CLI (`npm install -g @angular/cli`) — or just use `npx ng ...`

## Running the API

```bash
cd FlightStatus.Api
dotnet run --urls http://localhost:5080
```

Try it:

```bash
curl "http://localhost:5080/flights/status?flightNumber=AT101&date=2026-07-07"
```

### Deterministic test flight numbers

The stub providers are keyed off flight number (case-insensitive); date is
validated but doesn't change the canned response. Use any `yyyy-MM-dd` date.

| flightNumber | Scenario | Expected result |
|---|---|---|
| `AT101` | Both providers respond, AeroTrack has the later timestamp | Delayed (AeroTrack) |
| `QF202` | Only QuickFlight has data | OnTime (QuickFlight) |
| `AT303` | Only AeroTrack has data | Cancelled (AeroTrack) |
| `DV404` | Both respond, AeroTrack later | Diverted (AeroTrack) |
| `ZZ999` | Neither provider has data | Unknown (Source: None) |
| `ER500` | AeroTrack simulates a failure, QuickFlight covers | OnTime (QuickFlight) |

Missing/invalid `flightNumber` or `date` → `400` with `{ "error": "..." }`.

## Running the frontend

```bash
cd flight-status-ui
npm install
npx ng serve
```

Open `http://localhost:4200`. It calls the API at `http://localhost:5080` by
default (`src/environments/environment.ts`) — start the API first.

## Running the tests

```bash
cd FlightStatus.Tests
dotnet test
```

**Note on this submission's dev environment:** these tests were written and
their logic was hand-verified against the real provider/service code (see
`reflection.md` for exactly how), but `dotnet test` could not be *executed*
in the sandbox this was built in, because that sandbox has no network access
to `nuget.org` and therefore can't restore `xunit`, `Microsoft.NET.Test.Sdk`,
or `coverlet.collector`. On a normal machine or CI runner with standard
internet access this is a non-issue — `dotnet restore && dotnet test` should
just work. **Please run `dotnet test` yourself before/while reviewing** to get
a real pass/fail signal; see "What to do manually" below.

A repo-root `NuGet.config` currently clears all package sources (needed so the
API project, which has zero external dependencies, could still build in the
sandbox). **Delete or edit this file** before running `dotnet test` on a
normal machine, or restore will fail with the same NU1100 error the sandbox
hit.

## Assumptions

See `spec.md` §8 for the full list. Highlights:

1. The 15-minute OnTime/Delayed threshold from the brief is assumed to be
   already applied upstream by each real provider; the stubs hardcode final
   statuses rather than deriving them from timestamps client-side.
2. Tie on `lastUpdatedUtc` between providers → AeroTrack preferred (richer data).
3. Provider exceptions are logged and treated as "no data," not surfaced as
   API errors, unless *both* providers fail — even then the endpoint returns
   `200` with `Unknown`, per the brief ("return Unknown with an appropriate
   message"), not a `5xx`.
4. Stub responses are keyed by flight number only, not by date, since the
   ground rules ask for deterministic fixtures rather than a calendar
   simulation.

## Copilot / AI usage

This submission was built with AI pair-programming throughout (spec, backend,
tests, frontend, and this documentation). See `prompts.md` for the significant
prompts used and what was accepted vs. adjusted.

## What to do manually

The items below need a real machine with normal internet access and/or human
judgment — they weren't possible (or weren't appropriate for AI to decide
unilaterally) in the sandbox this was built in:

1. **Run `dotnet test` for real.** Delete/edit `NuGet.config` at the repo
   root (it currently clears package sources), then:
   ```bash
   cd FlightStatus.Tests
   dotnet restore
   dotnet test
   ```
   Confirm all tests in `AeroTrackProviderTests`, `QuickFlightProviderTests`,
   `FlightStatusServiceSelectionTests`, and `FlightStatusServiceTests` pass.
   They were logic-verified via a disposable harness (see `reflection.md`)
   but never run through the actual xUnit runner.

2. **Run `ng build --configuration production` once with normal internet
   access** and confirm Google Fonts inlining works if you want it — I
   disabled that specific optimization step (`optimization.fonts` in
   `angular.json`) only because the sandbox couldn't reach
   `fonts.googleapis.com`. You can safely re-enable it:
   ```json
   "optimization": { "scripts": true, "styles": true, "fonts": true }
   ```

3. **Rename `submissions/candidate/` to `submissions/<your-actual-name>/`**
   to match the required submission structure — `candidate` was a placeholder.

4. **Double-check CORS** in `FlightStatus.Api/Program.cs` — it's currently
   wide open (`AllowAnyOrigin`) for local dev convenience. Tighten this if
   you deploy anywhere beyond localhost.

5. **Push to GitHub (or zip) and confirm the commit history** shows `spec.md`
   committed before any implementation files, since the evaluator checks
   commit timestamps — this should already be true (see `git log`), but
   worth a final check after any rebasing/squashing.

6. **Read `reflection.md`** and fill in your own take on what you'd change,
   once you've seen the evaluator's actual scoring — it currently only has
   my own self-assessment and known gaps, not real evaluator feedback (this
   submission hasn't been scored yet).

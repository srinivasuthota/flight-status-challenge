# Prompts

I used Claude as an AI pair-programmer throughout this challenge. My workflow
was: define the requirement for each piece first (either from the case study
brief directly, or from `spec.md` once it existed), have Claude build against
it, then review and verify before moving to the next piece. The actual chat
messages that triggered each build step were often short ("ok", "continue the
development") because the real specification had already been set and agreed
in `spec.md` — that document, not the chat prompt, was the actual requirement
each build step was held to. Below, each step shows the requirement that
governed it, the prompt that triggered the build, and what I reviewed/verified
before accepting the result.

---

### Step 0 — Understand the requirement

**Requirement:** Understand the full case study brief before deciding
anything, so later steps aren't guessing at scope.
**Prompt:** "explain the requirement" (after uploading the challenge PDF).
**Reviewed:** Checked Claude's breakdown (scenario, both providers, the
unified status enum, the selection rule, functional scope, the 8 evaluator
dimensions, folder structure, ground rules) against my own read of the PDF.
Matched. Used this as the checklist for everything after.

### Step 1 — Design the data model first (spec.md)

**Requirement:** Per the brief, `spec.md` — the data model and interface
definitions — had to be written and committed *before* any implementation
file, with commit order checked by the evaluator. It had to define: the
unified `FlightStatusCode` enum, the `FlightStatusResult` response shape, the
`IFlightStatusProvider` abstraction, status-mapping rules for both providers'
own vocabularies, the provider-selection rule (later `lastUpdatedUtc` wins,
brief doesn't say what happens on a tie), the full API contract, and a
deterministic fixture set covering every response combination (both provide
data, one only, neither, and a provider failure).
**Prompt:** "ok" (continuing into development, spec first).
**Reviewed and required a change:** the brief left the tie-break case
undefined; I required an explicit rule (AeroTrack wins on equal timestamp)
rather than leaving it ambiguous in code. Approved the rest and had it
committed as the first commit, before any `.cs`/`.ts` file.

### Step 2 — Build the backend against spec.md

**Requirement:** Implement `FlightStatus.Api` exactly to `spec.md`'s
contract — the models, `IFlightStatusProvider` with two DI-registered stub
implementations (endpoint must not reference concrete provider types), the
selection service, and the `GET /flights/status` endpoint with 400 validation
on missing flightNumber/date.
**Prompt:** "continue the development."
**Verified before accepting:** ran the API locally and hit every fixture
scenario from spec.md (`AT101`, `QF202`, `AT303`, `DV404`, `ZZ999`, `ER500`)
plus the validation edge cases, and checked the raw JSON against the
contract — caught and required a fix where status was serializing as an
integer instead of the string values spec.md specified.

### Step 3 — Build test coverage against spec.md's selection rules

**Requirement:** Unit tests covering the normalisation rules (both providers'
status-mapping tables) and the provider-selection logic specifically — every
response combination from spec.md's fixture table (both respond incl. the
tie-break, one-only x2, neither, one-fails) — since this is explicitly one of
the 8 graded dimensions.
**Prompt:** continuation of "continue the development" into
`FlightStatus.Tests`.
**Verified before accepting as done:** once I had the project on my own
machine, ran `dotnet test` myself:
```
Passed!  - Failed: 0, Passed: 29, Skipped: 0, Total: 29, Duration: 17 ms
```
I did not accept "tests written" as equivalent to "tests passing" — this
step wasn't closed until I had a real, independently-run result.

### Step 4 — Build the frontend against spec.md's UI contract

**Requirement:** Search form (flight number + date), a result card showing
the unified status colour-coded per the brief (green/OnTime, amber/Delayed,
red/Cancelled or Diverted, grey/Unknown), AeroTrack-only fields
(terminal/gate/delay reason) shown only when present, and a visible error
state on API failure.
**Prompt:** continuation of "continue the development" into
`flight-status-ui`.
**Reviewed and verified:** approved the visual direction (a dark ops-console
theme suited to a support-agent tool, Claude's own call), then ran the API
and `ng serve` together and used the live app in a browser — confirmed
`AT101` renders as an amber card with terminal `3`, gate `B12`, and the
correct delay reason, matching what the API actually returned.

### Step 5 — Assemble required documentation

**Requirement:** Per the brief's submission structure — README (setup +
assumptions), `prompts.md`, `reflection.md` — plus an explicit list of what
still needed my own machine or judgment.
**Prompt:** "give what mentioned in the case study and suggest what i need
to do manually."
**Reviewed:** accepted the structure, then worked through the manual
checklist myself over the following steps rather than treating the
submission as finished.

### Step 6 — Verify everything on my own machine

**Requirement:** Confirm the whole stack actually works outside the AI's own
sandbox, since a working demo there doesn't guarantee a clean clone works
elsewhere.
**What I did:** set the project up on my own Windows machine and hit real
issues along the way — `dotnet` not on PATH, a slow first build, `curl` not
available in cmd, and a leftover `NuGet.config` that blocked my own
`dotnet restore`. Diagnosed and fixed each one, then reran everything myself:
API correct on every fixture, frontend correct against the live API,
`dotnet test` at 29/29.

### Step 7 — Correct the documentation to reflect real results and real effort

**Requirement:** `reflection.md` and `prompts.md` had to reflect what
actually happened, not an earlier, more cautious draft written before I'd
run the tests myself.
**Prompt:** "update it and update prompt document as i did the development
after seeing the prompt it must like i given the request prompt," followed
by flagging that the prompt log didn't represent my effort accurately.
**What I required:** `reflection.md` updated with the real 29/29 test result
in place of the earlier "logic verified, not executed" caveat; `prompts.md`
restructured around the actual requirement driving each step (spec.md and
the brief) rather than just the short chat text that triggered each build,
so the record is both accurate and representative of the review/verification
work behind each "ok."

---

## What I verified myself, not just accepted

- Every backend claim was checked by running the API and hitting every
  fixture scenario, not by reading generated code and trusting it.
- Ran `dotnet test` myself and got an independently confirmed 29/29 — the
  tests weren't treated as done until they'd actually been executed.
- Ran the frontend against the live API myself and confirmed the UI, colour
  coding, and conditional fields behave correctly.
- Diagnosed and fixed every local setup issue myself.
- Reviewed this file itself critically and required it be corrected when it
  under-represented the review and verification work behind short prompts.
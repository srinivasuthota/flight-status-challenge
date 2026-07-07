# Flight Status — Spec

Written before implementation. This defines the data model, provider abstraction,
normalisation rules, and API contract. Implementation must conform to this document;
if implementation diverges, this file is updated first and the change is noted in
`reflection.md`.

## 1. Domain model

### 1.1 Unified status enum

```csharp
public enum FlightStatusCode
{
    OnTime,
    Delayed,
    Cancelled,
    Diverted,
    Unknown
}
```

| Value      | Meaning                                                        |
|------------|-----------------------------------------------------------------|
| OnTime     | Departure/arrival within 15 minutes of schedule                 |
| Delayed    | Departure or arrival pushed beyond 15 minutes                   |
| Cancelled  | Flight will not operate                                         |
| Diverted   | Flight landed at a different airport                            |
| Unknown    | Provider returned no usable status, or no provider responded    |

### 1.2 Unified result — `FlightStatusResult`

This is the shape returned by the API, regardless of which provider (if any) supplied
the data.

```csharp
public record FlightStatusResult
{
    public string FlightNumber { get; init; }
    public DateOnly Date { get; init; }

    public FlightStatusCode Status { get; init; }
    public string Message { get; init; } // human-readable summary, always present

    public DateTimeOffset? ScheduledDeparture { get; init; }
    public DateTimeOffset? ActualDeparture { get; init; }
    public DateTimeOffset? ScheduledArrival { get; init; }
    public DateTimeOffset? ActualArrival { get; init; }

    // AeroTrack-only fields. Null when the source provider didn't supply them
    // (QuickFlight, or no provider responded).
    public string? Terminal { get; init; }
    public string? Gate { get; init; }
    public string? DelayReason { get; init; }

    public string Source { get; init; }          // "AeroTrack" | "QuickFlight" | "None"
    public DateTimeOffset? LastUpdatedUtc { get; init; }
}
```

Assumption: `Source = "None"` and `LastUpdatedUtc = null` when neither provider responded.

### 1.3 Provider-internal models

Each provider returns its own raw shape (mirroring "different field naming" in the brief).
These are internal to the provider implementation and never leave the provider layer —
the endpoint only ever sees `FlightStatusResult`.

```csharp
// AeroTrack raw response (verbose, own vocabulary)
public record AeroTrackResponse
{
    public string FlightNo { get; init; }
    public string StatusCode { get; init; }      // "ON_TIME" | "DELAYED" | "CANCELLED" | "DIVERTED" | other/unknown
    public DateTimeOffset SchedDepUtc { get; init; }
    public DateTimeOffset? ActualDepUtc { get; init; }
    public DateTimeOffset SchedArrUtc { get; init; }
    public DateTimeOffset? ActualArrUtc { get; init; }
    public string? TerminalCode { get; init; }
    public string? GateCode { get; init; }
    public string? DelayReasonText { get; init; }
    public DateTimeOffset LastUpdatedUtc { get; init; }
}

// QuickFlight raw response (minimal)
public record QuickFlightResponse
{
    public string Flight { get; init; }
    public string Status { get; init; }           // "OK" | "LATE" | "CANCELLED" | other/unknown
    public DateTimeOffset DepartureScheduled { get; init; }
    public DateTimeOffset ArrivalScheduled { get; init; }
    public DateTimeOffset LastUpdatedUtc { get; init; }
}
```

Assumption: QuickFlight never reports "Diverted" (its brief only mentions status +
scheduled times, no indication of divert detection) — a `Status` value QuickFlight
doesn't recognise maps to `Unknown` rather than being guessed.

## 2. Provider abstraction

```csharp
public interface IFlightStatusProvider
{
    string Name { get; } // "AeroTrack" | "QuickFlight" — used for Source and logging

    // Returns null if the provider "doesn't respond" (simulated failure/timeout/no data),
    // otherwise a raw response already mapped into a common intermediate the normaliser can read.
    Task<ProviderReading?> GetStatusAsync(string flightNumber, DateOnly date, CancellationToken ct);
}
```

`ProviderReading` is a small internal DTO that both stub implementations produce
(after mapping their own raw response), so the normaliser has one shape to work with:

```csharp
public record ProviderReading
{
    public required string SourceName { get; init; }
    public required FlightStatusCode Status { get; init; }
    public DateTimeOffset? ScheduledDeparture { get; init; }
    public DateTimeOffset? ActualDeparture { get; init; }
    public DateTimeOffset? ScheduledArrival { get; init; }
    public DateTimeOffset? ActualArrival { get; init; }
    public string? Terminal { get; init; }
    public string? Gate { get; init; }
    public string? DelayReason { get; init; }
    public required DateTimeOffset LastUpdatedUtc { get; init; }
}
```

Design note: the interface returns `Task<ProviderReading?>` (nullable) rather than throwing,
so "provider has no data for this flight" is a normal, expected outcome — not an exception.
Actual provider *failures* (simulated exceptions/timeouts) are caught by the calling service
and logged, then treated the same as "no data" for selection purposes (see §4).

## 3. Normalisation rules (status mapping)

### AeroTrack `StatusCode` → `FlightStatusCode`
| AeroTrack value | Unified |
|---|---|
| `ON_TIME` | OnTime |
| `DELAYED` | Delayed |
| `CANCELLED` | Cancelled |
| `DIVERTED` | Diverted |
| anything else / missing | Unknown |

### QuickFlight `Status` → `FlightStatusCode`
| QuickFlight value | Unified |
|---|---|
| `OK` | OnTime |
| `LATE` | Delayed |
| `CANCELLED` | Cancelled |
| anything else / missing | Unknown |

Assumption: the 15-minute threshold mentioned in the brief ("within 15 minutes of
schedule" = OnTime, "pushed beyond 15 minutes" = Delayed) is assumed to already be
applied upstream by each provider when it decides its own status code — the stubs
hardcode pre-decided statuses rather than recomputing the threshold from actual vs.
scheduled times client-side. This is called out explicitly in `reflection.md`/README
as a simplification, since real providers would encode this decision differently and
a production system might need to re-derive status from raw timestamps instead of
trusting the provider's label.

## 4. Provider selection logic

Given the results of calling both providers (each may succeed with a reading, return
no data, or fail):

1. Both providers return a reading → **pick the one with the later `LastUpdatedUtc`.**
   Tie → prefer AeroTrack (richer data).
2. Exactly one provider returns a reading → use that one.
3. Neither provider returns a reading (both null/failed) → return `Unknown` with
   message `"No status available for this flight from either provider."`, `Source = "None"`.

Provider exceptions (simulated outages) are caught, logged with provider name + flight
number, and treated as "no reading" — they must not surface as a 500 to the caller
unless *both* providers throw, in which case the endpoint still returns 200 with an
`Unknown` result (the brief asks for "Unknown with an appropriate message" for the
neither-responds case, not an HTTP error).

## 5. API contract

```
GET /flights/status?flightNumber={code}&date={yyyy-MM-dd}
```

**Validation**
- `flightNumber` required, non-empty → 400 `{ "error": "flightNumber is required" }` if missing
- `date` required, must parse as `yyyy-MM-dd` → 400 `{ "error": "date is required and must be yyyy-MM-dd" }` if missing/invalid

**Success — 200**
```json
{
  "flightNumber": "AT101",
  "date": "2026-07-07",
  "status": "Delayed",
  "message": "Flight AT101 is delayed.",
  "scheduledDeparture": "2026-07-07T09:00:00Z",
  "actualDeparture": "2026-07-07T09:42:00Z",
  "scheduledArrival": "2026-07-07T11:00:00Z",
  "actualArrival": null,
  "terminal": "3",
  "gate": "B12",
  "delayReason": "Air traffic control",
  "source": "AeroTrack",
  "lastUpdatedUtc": "2026-07-07T09:45:00Z"
}
```

**Bad request — 400**
```json
{ "error": "flightNumber is required" }
```

## 6. Stub provider data (deterministic)

Both stub providers key off `flightNumber` (case-insensitive). `date` is accepted but
does not change the canned response, since stubs are deterministic fixtures, not a
calendar-aware simulation. The fixed set of flight numbers, used consistently across
implementation and tests:

| flightNumber | AeroTrack responds? | QuickFlight responds? | Expected unified status | Notes |
|---|---|---|---|---|
| `AT101` | Yes (Delayed) | Yes (OnTime, older timestamp) | Delayed | Both respond; AeroTrack has later `lastUpdatedUtc` → wins |
| `QF202` | No | Yes (OnTime) | OnTime | Only QuickFlight has data |
| `AT303` | Yes (Cancelled) | No | Cancelled | Only AeroTrack has data |
| `DV404` | Yes (Diverted) | Yes (Delayed, older timestamp) | Diverted | Both respond; AeroTrack later → wins |
| `ZZ999` | No | No | Unknown | Neither has data |
| `ER500` | Throws exception | Yes (OnTime) | OnTime | AeroTrack simulated failure; QuickFlight covers |

## 7. Frontend model (TypeScript, mirrors §1.2)

```typescript
export type FlightStatusCode = 'OnTime' | 'Delayed' | 'Cancelled' | 'Diverted' | 'Unknown';

export interface FlightStatusResult {
  flightNumber: string;
  date: string; // yyyy-MM-dd
  status: FlightStatusCode;
  message: string;
  scheduledDeparture: string | null;
  actualDeparture: string | null;
  scheduledArrival: string | null;
  actualArrival: string | null;
  terminal: string | null;
  gate: string | null;
  delayReason: string | null;
  source: string;
  lastUpdatedUtc: string | null;
}
```

Colour mapping (per brief):
- OnTime → green
- Delayed → amber
- Cancelled, Diverted → red
- Unknown → grey

AeroTrack-only fields (`terminal`, `gate`, `delayReason`) render only when non-null.

## 8. Assumptions (summary)

1. Status thresholding (15 min) is assumed already applied by each provider; stubs hardcode final statuses rather than deriving them from timestamps.
2. Tie on `lastUpdatedUtc` → AeroTrack preferred (richer data source).
3. Provider exceptions are logged and treated as "no data," not surfaced as API errors, unless both fail (still 200 + Unknown).
4. Stub responses are keyed by flight number only (date is validated but not branched on), since the brief requires deterministic fixtures rather than a full calendar simulation.
5. QuickFlight cannot report `Diverted`; unrecognised/absent status always maps to `Unknown` rather than inferred.

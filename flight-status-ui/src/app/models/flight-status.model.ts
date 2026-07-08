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

export interface ApiError {
  error: string;
}

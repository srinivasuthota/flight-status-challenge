import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable, catchError, throwError } from 'rxjs';
import { ApiError, FlightStatusResult } from '../models/flight-status.model';
import { environment } from '../../environments/environment';

@Injectable({ providedIn: 'root' })
export class FlightStatusApiService {
  constructor(private readonly http: HttpClient) {}

  getStatus(flightNumber: string, date: string): Observable<FlightStatusResult> {
    const url = `${environment.apiBaseUrl}/flights/status`;
    return this.http
      .get<FlightStatusResult>(url, { params: { flightNumber, date } })
      .pipe(catchError((err: HttpErrorResponse) => throwError(() => this.toApiError(err))));
  }

  private toApiError(err: HttpErrorResponse): ApiError {
    if (err.status === 0) {
      return { error: 'Could not reach the Flight Status service. Check that the API is running.' };
    }
    if (err.error && typeof err.error === 'object' && 'error' in err.error) {
      return err.error as ApiError;
    }
    return { error: `Unexpected error (HTTP ${err.status}).` };
  }
}

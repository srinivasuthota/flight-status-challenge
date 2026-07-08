import { CommonModule } from '@angular/common';
import { Component, signal } from '@angular/core';
import { SearchFormComponent, SearchQuery } from './components/search-form/search-form';
import { ResultCardComponent } from './components/result-card/result-card';
import { FlightStatusApiService } from './services/flight-status-api.service';
import { ApiError, FlightStatusResult } from './models/flight-status.model';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [CommonModule, SearchFormComponent, ResultCardComponent],
  templateUrl: './app.html',
  styleUrl: './app.css',
})
export class App {
  loading = signal(false);
  result = signal<FlightStatusResult | null>(null);
  error = signal<ApiError | null>(null);
  searched = signal(false);

  constructor(private readonly api: FlightStatusApiService) {}

  onSearch(query: SearchQuery): void {
    this.loading.set(true);
    this.error.set(null);
    this.result.set(null);
    this.searched.set(true);

    this.api.getStatus(query.flightNumber, query.date).subscribe({
      next: (res) => {
        this.result.set(res);
        this.loading.set(false);
      },
      error: (err: ApiError) => {
        this.error.set(err);
        this.loading.set(false);
      },
    });
  }
}

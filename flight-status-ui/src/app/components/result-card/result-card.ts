import { CommonModule } from '@angular/common';
import { Component, Input } from '@angular/core';
import { FlightStatusCode, FlightStatusResult } from '../../models/flight-status.model';

@Component({
  selector: 'app-result-card',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './result-card.html',
  styleUrl: './result-card.css',
})
export class ResultCardComponent {
  @Input({ required: true }) result!: FlightStatusResult;

  get statusClass(): string {
    return statusToClass(this.result.status);
  }

  get hasAeroTrackDetail(): boolean {
    return this.result.terminal !== null || this.result.gate !== null || this.result.delayReason !== null;
  }

  formatTime(iso: string | null): string {
    if (!iso) return '—';
    const d = new Date(iso);
    return d.toLocaleString(undefined, {
      month: 'short',
      day: 'numeric',
      hour: '2-digit',
      minute: '2-digit',
    });
  }
}

export function statusToClass(status: FlightStatusCode): string {
  switch (status) {
    case 'OnTime':
      return 'ontime';
    case 'Delayed':
      return 'delayed';
    case 'Cancelled':
    case 'Diverted':
      return 'critical';
    default:
      return 'unknown';
  }
}

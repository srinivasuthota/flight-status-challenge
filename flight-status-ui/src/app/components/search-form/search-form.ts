import { CommonModule } from '@angular/common';
import { Component, EventEmitter, Input, Output } from '@angular/core';
import { FormsModule } from '@angular/forms';

export interface SearchQuery {
  flightNumber: string;
  date: string;
}

@Component({
  selector: 'app-search-form',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './search-form.html',
  styleUrl: './search-form.css',
})
export class SearchFormComponent {
  @Input() loading = false;
  @Output() search = new EventEmitter<SearchQuery>();

  flightNumber = '';
  date = this.today();
  touched = false;

  get flightNumberInvalid(): boolean {
    return this.touched && this.flightNumber.trim().length === 0;
  }

  get dateInvalid(): boolean {
    return this.touched && this.date.trim().length === 0;
  }

  submit(): void {
    this.touched = true;
    if (this.flightNumber.trim().length === 0 || this.date.trim().length === 0) {
      return;
    }
    this.search.emit({ flightNumber: this.flightNumber.trim().toUpperCase(), date: this.date });
  }

  private today(): string {
    const d = new Date();
    const yyyy = d.getFullYear();
    const mm = String(d.getMonth() + 1).padStart(2, '0');
    const dd = String(d.getDate()).padStart(2, '0');
    return `${yyyy}-${mm}-${dd}`;
  }
}

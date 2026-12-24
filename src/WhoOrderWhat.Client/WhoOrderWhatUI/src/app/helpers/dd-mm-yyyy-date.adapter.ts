import { Injectable } from '@angular/core';
import { MatDateFormats, NativeDateAdapter } from '@angular/material/core';

/** DD/MM/YYYY display/parse token — kept in one place so the adapter and formats stay in sync. */
const DD_MM_YYYY = 'DD/MM/YYYY';

function pad(value: number): string {
  return value.toString().padStart(2, '0');
}

/** Date adapter that renders and parses the picker input as DD/MM/YYYY, independent of locale. */
@Injectable()
export class DdMmYyyyDateAdapter extends NativeDateAdapter {
  override format(date: Date, displayFormat: unknown): string {
    if (displayFormat === DD_MM_YYYY) {
      return `${pad(date.getDate())}/${pad(date.getMonth() + 1)}/${date.getFullYear()}`;
    }
    return super.format(date, displayFormat as object);
  }

  override parse(value: unknown): Date | null {
    if (typeof value === 'string') {
      const match = value.trim().match(/^(\d{1,2})\/(\d{1,2})\/(\d{4})$/);
      if (match) {
        const [, day, month, year] = match;
        return new Date(Number(year), Number(month) - 1, Number(day));
      }
    }
    return super.parse(value);
  }
}

/** Time shown/parsed as 12-hour with AM/PM, e.g. "2:30 PM". Used by the timepicker on service lines. */
const TIME_FORMAT: Intl.DateTimeFormatOptions = { hour: 'numeric', minute: '2-digit', hour12: true };

export const DD_MM_YYYY_FORMATS: MatDateFormats = {
  parse: {
    dateInput: DD_MM_YYYY,
    timeInput: TIME_FORMAT,
  },
  display: {
    dateInput: DD_MM_YYYY,
    monthYearLabel: { year: 'numeric', month: 'short' },
    dateA11yLabel: { year: 'numeric', month: 'long', day: 'numeric' },
    monthYearA11yLabel: { year: 'numeric', month: 'long' },
    timeInput: TIME_FORMAT,
    timeOptionLabel: TIME_FORMAT,
  },
};

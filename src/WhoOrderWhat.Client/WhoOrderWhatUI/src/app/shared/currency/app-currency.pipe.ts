import { Pipe, PipeTransform, inject, LOCALE_ID } from '@angular/core';
import { CurrencyPipe } from '@angular/common';

/** The demo bakery trades in one currency. Invoices use the same one on the server. */
export const CURRENCY_CODE = 'GBP';

/** Formats a number as the bakery's currency. */
@Pipe({ name: 'appCurrency' })
export class AppCurrencyPipe implements PipeTransform {
  private readonly currencyPipe = new CurrencyPipe(inject(LOCALE_ID));

  transform(value: number | string | null | undefined): string | null {
    return this.currencyPipe.transform(value, CURRENCY_CODE);
  }
}

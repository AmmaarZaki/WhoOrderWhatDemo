import { TestBed } from '@angular/core/testing';
import { AppCurrencyPipe } from './app-currency.pipe';

describe('AppCurrencyPipe', () => {
  it('formats amounts in pounds', () => {
    const pipe = TestBed.runInInjectionContext(() => new AppCurrencyPipe());
    expect(pipe.transform(1250.5)).toBe('£1,250.50');
  });
});

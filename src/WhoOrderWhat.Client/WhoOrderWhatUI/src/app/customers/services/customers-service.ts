import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, of, shareReplay, tap, finalize } from 'rxjs';
import { CustomerModel } from '../models/customer.model';
import { environment } from '../../../environments/environment';

@Injectable({
  providedIn: 'root',
})
export class CustomersService {
  private readonly httpClient = inject(HttpClient);
  private readonly baseUrl = `${environment.apiBaseUrl}/customers`;

  /** App-wide cache; the service is a root singleton so it survives tab switches. */
  private cachedCustomers: CustomerModel[] | null = null;
  private inFlight$: Observable<CustomerModel[]> | null = null;
  /** Bumped on every invalidation so a slow response from before it can't repopulate the cache. */
  private epoch = 0;

  /** Fetches customers once, then serves them from memory until the cache is invalidated. */
  public getCustomers(): Observable<CustomerModel[]> {
    if (this.cachedCustomers) {
      return of(this.cachedCustomers);
    }
    const epoch = this.epoch;
    this.inFlight$ ??= this.httpClient.get<CustomerModel[]>(this.baseUrl).pipe(
      tap((customers) => {
        if (epoch === this.epoch) {
          this.cachedCustomers = customers;
        }
      }),
      finalize(() => (this.inFlight$ = null)),
      shareReplay(1),
    );
    return this.inFlight$;
  }

  /** Drops the cache so the next read refetches. */
  public invalidateCustomers(): void {
    this.cachedCustomers = null;
    this.inFlight$ = null;
    this.epoch++;
  }

  public getCustomer(id: string): Observable<CustomerModel> {
    return this.httpClient.get<CustomerModel>(`${this.baseUrl}/${id}`);
  }

  public createCustomer(request: CustomerModel): Observable<void> {
    return this.httpClient
      .post<void>(`${this.baseUrl}/create`, request)
      .pipe(tap(() => this.invalidateCustomers()));
  }

  public updateCustomer(id: string, request: CustomerModel): Observable<void> {
    return this.httpClient
      .patch<void>(`${this.baseUrl}/${id}/update`, request)
      .pipe(tap(() => this.invalidateCustomers()));
  }
}

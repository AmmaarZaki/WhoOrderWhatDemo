import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, of, shareReplay, tap, finalize } from 'rxjs';
import { ServiceModel } from '../models/service.model';
import { ServiceRequestModel } from '../models/requests/service-request.model';
import { ServiceStatus } from '../enums/service-status.enum';
import { environment } from '../../../environments/environment';

@Injectable({
  providedIn: 'root',
})
export class ServicesService {
  private readonly httpClient = inject(HttpClient);
  // The backend domain name is "solutions"; the UI presents these as "services".
  private readonly baseUrl = `${environment.apiBaseUrl}/solutions`;

  /** App-wide cache of the catalogue; the service is a root singleton so it survives tab switches. */
  private cachedServices: ServiceModel[] | null = null;
  private inFlight$: Observable<ServiceModel[]> | null = null;
  /** Bumped on every invalidation so a slow response from before it can't repopulate the cache. */
  private epoch = 0;

  /** Fetches the catalogue once, then serves it from memory until the cache is invalidated. */
  public getServices(): Observable<ServiceModel[]> {
    if (this.cachedServices) {
      return of(this.cachedServices);
    }
    // First caller triggers the request; concurrent callers share it (shareReplay).
    const epoch = this.epoch;
    this.inFlight$ ??= this.httpClient.get<ServiceModel[]>(this.baseUrl).pipe(
      tap((services) => {
        if (epoch === this.epoch) {
          this.cachedServices = services;
        }
      }),
      finalize(() => (this.inFlight$ = null)),
      shareReplay(1),
    );
    return this.inFlight$;
  }

  /** Drops the cache so the next read refetches. Called automatically after a mutation. */
  public invalidateServices(): void {
    this.cachedServices = null;
    this.inFlight$ = null;
    this.epoch++;
  }

  public createService(request: ServiceRequestModel): Observable<void> {
    return this.httpClient
      .post<void>(`${this.baseUrl}/create`, request)
      .pipe(tap(() => this.invalidateServices()));
  }

  public updateService(id: string, request: ServiceRequestModel): Observable<void> {
    return this.httpClient
      .patch<void>(`${this.baseUrl}/${id}/update`, request)
      .pipe(tap(() => this.invalidateServices()));
  }

  public updateServiceStatus(id: string, status: ServiceStatus): Observable<void> {
    return this.httpClient
      .patch<void>(`${this.baseUrl}/${id}/status`, status)
      .pipe(tap(() => this.invalidateServices()));
  }
}

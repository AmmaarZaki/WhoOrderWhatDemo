import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, of, shareReplay, tap, finalize } from 'rxjs';
import { ProductModel } from '../models/product.model';
import { environment } from '../../../environments/environment';
import { ProductRequestModel } from '../models/requests/product-request.model';
import { ProductStatus } from '../enums/product-status.enum';

@Injectable({
  providedIn: 'root',
})
export class ProductsService {
  private readonly httpClient = inject(HttpClient);
  private readonly baseUrl = `${environment.apiBaseUrl}/products`;

  /** App-wide cache of the catalogue; the service is a root singleton so it survives tab switches. */
  private cachedProducts: ProductModel[] | null = null;
  private inFlight$: Observable<ProductModel[]> | null = null;
  /** Bumped on every invalidation so a slow response from before it can't repopulate the cache. */
  private epoch = 0;

  /** Fetches the catalogue once, then serves it from memory until the cache is invalidated. */
  public getProducts(): Observable<ProductModel[]> {
    if (this.cachedProducts) {
      return of(this.cachedProducts);
    }
    // First caller triggers the request; concurrent callers share it (shareReplay).
    const epoch = this.epoch;
    this.inFlight$ ??= this.httpClient.get<ProductModel[]>(this.baseUrl).pipe(
      tap((products) => {
        if (epoch === this.epoch) {
          this.cachedProducts = products;
        }
      }),
      finalize(() => (this.inFlight$ = null)),
      shareReplay(1),
    );
    return this.inFlight$;
  }

  /** Drops the cache so the next read refetches. Called automatically after a mutation. */
  public invalidateProducts(): void {
    this.cachedProducts = null;
    this.inFlight$ = null;
    this.epoch++;
  }

  public getProduct(id: string): Observable<ProductModel> {
    return this.httpClient.get<ProductModel>(`${this.baseUrl}/${id}`);
  }

  public createProduct(request: ProductRequestModel): Observable<void> {
    return this.httpClient
      .post<void>(`${this.baseUrl}/create`, request)
      .pipe(tap(() => this.invalidateProducts()));
  }

  public updateProduct(id: string, request: ProductRequestModel): Observable<void> {
    return this.httpClient
      .patch<void>(`${this.baseUrl}/${id}/update`, request)
      .pipe(tap(() => this.invalidateProducts()));
  }

  public updateProductStatus(id: string, status: ProductStatus): Observable<void> {
    return this.httpClient
      .patch<void>(`${this.baseUrl}/${id}/status`, status)
      .pipe(tap(() => this.invalidateProducts()));
  }
}

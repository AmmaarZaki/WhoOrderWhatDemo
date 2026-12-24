import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, of, shareReplay, tap, finalize } from 'rxjs';
import { ExtractOrderRequestModel } from '../../inbox/models/requests/extract-order-request.model';
import { ExtractedOrderModel } from '../../inbox/models/representations/extracted-order.model';
import { CreateOrderRequestModel } from '../models/requests/create-order-request.model';
import { OrderModel } from '../models/order.model';
import { environment } from '../../../environments/environment';
import { UpdateOrderRequestModel } from '../models/requests/update-order-request.model';
import { OrderStatus } from '../enums/order-status.enum';
import { CustomersService } from '../../customers/services/customers-service';
import { ProductsService } from '../../products/services/products-service';
import { ServicesService } from '../../services/services/services-service';

@Injectable({
  providedIn: 'root',
})
export class OrdersService {
  private readonly httpClient = inject(HttpClient);
  private readonly customersService = inject(CustomersService);
  private readonly productsService = inject(ProductsService);
  private readonly servicesService = inject(ServicesService);
  private readonly baseUrl = `${environment.apiBaseUrl}/orders`;

  /** App-wide cache; the service is a root singleton so it survives tab switches. */
  private cachedOrders: OrderModel[] | null = null;
  private inFlight$: Observable<OrderModel[]> | null = null;
  /** Bumped on every invalidation so a slow response from before it can't repopulate the cache. */
  private epoch = 0;

  /** `botCheckToken` is null when the bot check is switched off. */
  public extractOrders(
    request: ExtractOrderRequestModel,
    botCheckToken: string | null,
  ): Observable<ExtractedOrderModel> {
    return this.httpClient.post<ExtractedOrderModel>(`${this.baseUrl}/extract`, request, {
      headers: botCheckToken ? { 'X-Turnstile-Token': botCheckToken } : {},
    });
  }

  /** Fetches orders once, then serves them from memory until the cache is invalidated. */
  public getOrders(): Observable<OrderModel[]> {
    if (this.cachedOrders) {
      return of(this.cachedOrders);
    }
    const epoch = this.epoch;
    this.inFlight$ ??= this.httpClient.get<OrderModel[]>(this.baseUrl).pipe(
      tap((orders) => {
        if (epoch === this.epoch) {
          this.cachedOrders = orders;
        }
      }),
      finalize(() => (this.inFlight$ = null)),
      shareReplay(1),
    );
    return this.inFlight$;
  }

  public createOrder(request: CreateOrderRequestModel): Observable<void> {
    return this.httpClient.post<void>(`${this.baseUrl}/create`, request).pipe(
      tap(() => {
        this.invalidateOrders();
        // Creating an order can also add a new customer, product or service.
        this.customersService.invalidateCustomers();
        this.productsService.invalidateProducts();
        this.servicesService.invalidateServices();
      }),
    );
  }

  public updateOrder(id: string, request: UpdateOrderRequestModel): Observable<void> {
    return this.httpClient
      .patch<void>(`${this.baseUrl}/${id}/update`, request)
      .pipe(tap(() => this.invalidateOrders()));
  }

  public updateOrderStatus(id: string, status: OrderStatus): Observable<void> {
    return this.httpClient
      .patch<void>(`${this.baseUrl}/${id}/status`, status)
      .pipe(tap(() => this.invalidateOrders()));
  }

  /** Drops the cache so the next read refetches. Called automatically after a mutation. */
  public invalidateOrders(): void {
    this.cachedOrders = null;
    this.inFlight$ = null;
    this.epoch++;
  }
}

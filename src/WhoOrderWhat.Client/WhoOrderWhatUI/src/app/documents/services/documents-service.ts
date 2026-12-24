import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ExtraCostRequestModel } from '../models/requests/extra-cost-request.model';

@Injectable({
  providedIn: 'root',
})
export class DocumentsService {
  private readonly httpClient = inject(HttpClient);
  private readonly baseUrl = `${environment.apiBaseUrl}/documents`;

  /** Generates the invoice PDF for an order, returning the raw file blob. */
  public generateInvoice(orderId: string, extraCosts: ExtraCostRequestModel[]): Observable<Blob> {
    return this.httpClient.post(`${this.baseUrl}/orders/${orderId}/invoice`, extraCosts, {
      responseType: 'blob',
    });
  }
}

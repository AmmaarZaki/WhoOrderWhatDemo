import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';

import { DocumentsService } from './documents-service';

describe('DocumentsService', () => {
  let service: DocumentsService;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(DocumentsService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  it('posts the extra costs and requests a PDF blob for the order', () => {
    const extras = [{ name: 'Shipping', price: 10 }];
    const pdf = new Blob(['%PDF'], { type: 'application/pdf' });
    let received: Blob | undefined;

    service
      .generateInvoice('order-1', extras)
      .subscribe((blob) => (received = blob));

    const request = httpMock.expectOne((req) => req.url.endsWith('/documents/orders/order-1/invoice'));
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual(extras);
    expect(request.request.responseType).toBe('blob');

    request.flush(pdf);
    expect(received).toBe(pdf);
  });
});

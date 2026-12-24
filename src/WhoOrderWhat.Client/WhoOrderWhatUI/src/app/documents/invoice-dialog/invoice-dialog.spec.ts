import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';

import { OrderStatus } from '../../orders/enums/order-status.enum';
import { OrderModel } from '../../orders/models/order.model';
import { InvoiceDialog } from './invoice-dialog';

const testOrder: OrderModel = {
  id: '11111111-1111-1111-1111-111111111111',
  number: 1,
  customer: { id: '22222222-2222-2222-2222-222222222222', name: 'Acme' },
  products: [],
  solutions: [],
  totalPrice: 0,
  orderDate: new Date().toISOString(),
  status: OrderStatus.Pending,
};

describe('InvoiceDialog', () => {
  let component: InvoiceDialog;
  let fixture: ComponentFixture<InvoiceDialog>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [InvoiceDialog],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: MAT_DIALOG_DATA, useValue: testOrder },
        { provide: MatDialogRef, useValue: { close: () => {} } },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(InvoiceDialog);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});

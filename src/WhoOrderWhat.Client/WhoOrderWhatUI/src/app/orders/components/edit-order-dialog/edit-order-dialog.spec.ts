import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';

import { OrderStatus } from '../../enums/order-status.enum';
import { OrderModel } from '../../models/order.model';
import { EditOrderDialog } from './edit-order-dialog';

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

describe('EditOrderDialog', () => {
  let component: EditOrderDialog;
  let fixture: ComponentFixture<EditOrderDialog>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [EditOrderDialog],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: MAT_DIALOG_DATA, useValue: testOrder },
        { provide: MatDialogRef, useValue: { close: () => {} } },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(EditOrderDialog);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});

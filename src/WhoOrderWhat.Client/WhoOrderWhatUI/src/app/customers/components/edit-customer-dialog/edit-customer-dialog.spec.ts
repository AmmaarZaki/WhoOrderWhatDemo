import {ComponentFixture, TestBed} from '@angular/core/testing';
import {provideHttpClient} from '@angular/common/http';
import {provideHttpClientTesting} from '@angular/common/http/testing';
import {MAT_DIALOG_DATA, MatDialogRef} from '@angular/material/dialog';

import {CustomerModel} from '../../models/customer.model';
import {EditCustomerDialog} from './edit-customer-dialog';

const testCustomer: CustomerModel = {
  id: '11111111-1111-1111-1111-111111111111',
  name: 'Acme',
  email: 'acme@example.com',
};

describe('EditCustomerDialog', () => {
  let component: EditCustomerDialog;
  let fixture: ComponentFixture<EditCustomerDialog>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [EditCustomerDialog],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        {provide: MAT_DIALOG_DATA, useValue: testCustomer},
        {provide: MatDialogRef, useValue: {close: () => {}}},
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(EditCustomerDialog);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});

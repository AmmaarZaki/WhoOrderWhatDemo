import {ComponentFixture, TestBed} from '@angular/core/testing';
import {provideHttpClient} from '@angular/common/http';
import {provideHttpClientTesting} from '@angular/common/http/testing';
import {MatDialogRef} from '@angular/material/dialog';

import {CreateCustomerDialog} from './create-customer-dialog';

describe('CreateCustomerDialog', () => {
  let component: CreateCustomerDialog;
  let fixture: ComponentFixture<CreateCustomerDialog>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [CreateCustomerDialog],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        {provide: MatDialogRef, useValue: {close: () => {}}},
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(CreateCustomerDialog);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});

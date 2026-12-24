import {ComponentFixture, TestBed} from '@angular/core/testing';
import {provideHttpClient} from '@angular/common/http';
import {provideHttpClientTesting} from '@angular/common/http/testing';
import {MatDialogRef} from '@angular/material/dialog';

import {CreateProductDialog} from './create-product-dialog';

describe('CreateProductDialog', () => {
  let component: CreateProductDialog;
  let fixture: ComponentFixture<CreateProductDialog>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [CreateProductDialog],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        {provide: MatDialogRef, useValue: {close: () => {}}},
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(CreateProductDialog);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});

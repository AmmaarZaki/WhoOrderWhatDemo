import {ComponentFixture, TestBed} from '@angular/core/testing';
import {provideHttpClient} from '@angular/common/http';
import {provideHttpClientTesting} from '@angular/common/http/testing';
import {MAT_DIALOG_DATA, MatDialogRef} from '@angular/material/dialog';

import {ProductStatus} from '../../enums/product-status.enum';
import {ProductModel} from '../../models/product.model';
import {EditProductDialog} from './edit-product-dialog';

const testProduct: ProductModel = {
  id: '11111111-1111-1111-1111-111111111111',
  name: 'Red pen',
  price: 2.5,
  status: ProductStatus.Active,
};

describe('EditProductDialog', () => {
  let component: EditProductDialog;
  let fixture: ComponentFixture<EditProductDialog>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [EditProductDialog],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        {provide: MAT_DIALOG_DATA, useValue: testProduct},
        {provide: MatDialogRef, useValue: {close: () => {}}},
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(EditProductDialog);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});

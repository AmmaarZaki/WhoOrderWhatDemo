import {ComponentFixture, TestBed} from '@angular/core/testing';
import {provideHttpClient} from '@angular/common/http';
import {provideHttpClientTesting} from '@angular/common/http/testing';
import {MAT_DIALOG_DATA, MatDialogRef} from '@angular/material/dialog';

import {ServiceStatus} from '../../enums/service-status.enum';
import {ServiceModel} from '../../models/service.model';
import {EditServiceDialog} from './edit-service-dialog';

const testService: ServiceModel = {
  id: '11111111-1111-1111-1111-111111111111',
  name: 'Installation',
  price: 99.0,
  status: ServiceStatus.Active,
};

describe('EditServiceDialog', () => {
  let component: EditServiceDialog;
  let fixture: ComponentFixture<EditServiceDialog>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [EditServiceDialog],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        {provide: MAT_DIALOG_DATA, useValue: testService},
        {provide: MatDialogRef, useValue: {close: () => {}}},
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(EditServiceDialog);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});

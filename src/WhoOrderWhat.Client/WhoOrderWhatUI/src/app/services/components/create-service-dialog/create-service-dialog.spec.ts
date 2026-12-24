import {ComponentFixture, TestBed} from '@angular/core/testing';
import {provideHttpClient} from '@angular/common/http';
import {provideHttpClientTesting} from '@angular/common/http/testing';
import {MatDialogRef} from '@angular/material/dialog';

import {CreateServiceDialog} from './create-service-dialog';

describe('CreateServiceDialog', () => {
  let component: CreateServiceDialog;
  let fixture: ComponentFixture<CreateServiceDialog>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [CreateServiceDialog],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        {provide: MatDialogRef, useValue: {close: () => {}}},
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(CreateServiceDialog);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});

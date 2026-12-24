import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MatDialogRef } from '@angular/material/dialog';

import { DialogShell } from './dialog-shell';

describe('DialogShell', () => {
  let component: DialogShell;
  let fixture: ComponentFixture<DialogShell>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [DialogShell],
      providers: [{ provide: MatDialogRef, useValue: { close: () => {} } }],
    }).compileComponents();

    fixture = TestBed.createComponent(DialogShell);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});

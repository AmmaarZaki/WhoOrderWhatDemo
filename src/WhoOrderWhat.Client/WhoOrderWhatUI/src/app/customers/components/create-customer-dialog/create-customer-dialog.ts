import {Component, inject, signal} from '@angular/core';
import {FormControl, FormGroup, ReactiveFormsModule, Validators} from '@angular/forms';
import {finalize} from 'rxjs/operators';
import {HttpErrorResponse} from '@angular/common/http';
import {MatDialogModule, MatDialogRef} from '@angular/material/dialog';
import {MatFormFieldModule} from '@angular/material/form-field';
import {MatInputModule} from '@angular/material/input';
import {MatButtonModule} from '@angular/material/button';
import {MatProgressSpinnerModule} from '@angular/material/progress-spinner';
import {MatSnackBar} from '@angular/material/snack-bar';
import {CustomersService} from '../../services/customers-service';
import {CustomerModel} from '../../models/customer.model';
import {DialogShell} from '../../../shared/dialog/dialog-shell/dialog-shell';
import {phoneValidator} from '../../../shared/validators/phone.validator';

/** Empty Guid sentinel: the backend generates the real id on create. */
const NEW_ENTITY_ID = '00000000-0000-0000-0000-000000000000';

@Component({
  selector: 'app-create-customer-dialog',
  imports: [
    DialogShell,
    ReactiveFormsModule,
    MatDialogModule,
    MatFormFieldModule,
    MatInputModule,
    MatButtonModule,
    MatProgressSpinnerModule,
  ],
  templateUrl: './create-customer-dialog.html',
  styleUrl: './create-customer-dialog.scss',
})
export class CreateCustomerDialog {
  private readonly dialogRef = inject(MatDialogRef<CreateCustomerDialog>);
  private readonly customersService = inject(CustomersService);
  private readonly snackBar = inject(MatSnackBar);

  protected readonly isSaving = signal(false);

  readonly form = new FormGroup({
    name: new FormControl<string>('', {nonNullable: true, validators: Validators.required}),
    email: new FormControl<string>('', {nonNullable: true, validators: Validators.email}),
    phone: new FormControl<string>('', {nonNullable: true, validators: phoneValidator}),
    address: new FormControl<string>('', {nonNullable: true}),
  });

  protected onSave(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const raw = this.form.getRawValue();
    const customer: CustomerModel = {
      id: NEW_ENTITY_ID,
      name: raw.name.trim(),
      email: raw.email.trim() || undefined,
      phone: raw.phone.trim() || undefined,
      address: raw.address.trim() || undefined,
    };

    this.isSaving.set(true);
    this.customersService
      .createCustomer(customer)
      .pipe(finalize(() => this.isSaving.set(false)))
      .subscribe({
        next: () => {
          this.snackBar.open('Customer created.', 'Dismiss', { verticalPosition: 'top', duration: 3000 });
          this.dialogRef.close(true);
        },
        error: (error: HttpErrorResponse) => {
          console.error(error);
          this.snackBar.open('Could not create the customer.', 'Dismiss', { verticalPosition: 'top', duration: 3000 });
        },
      });
  }
}

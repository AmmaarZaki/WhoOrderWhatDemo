import {Component, inject, signal} from '@angular/core';
import {FormControl, FormGroup, ReactiveFormsModule, Validators} from '@angular/forms';
import {finalize} from 'rxjs/operators';
import {HttpErrorResponse} from '@angular/common/http';
import {MAT_DIALOG_DATA, MatDialogModule, MatDialogRef} from '@angular/material/dialog';
import {MatFormFieldModule} from '@angular/material/form-field';
import {MatInputModule} from '@angular/material/input';
import {MatButtonModule} from '@angular/material/button';
import {MatProgressSpinnerModule} from '@angular/material/progress-spinner';
import {MatSnackBar} from '@angular/material/snack-bar';
import {CustomersService} from '../../services/customers-service';
import {CustomerModel} from '../../models/customer.model';
import {DialogShell} from '../../../shared/dialog/dialog-shell/dialog-shell';
import {phoneValidator} from '../../../shared/validators/phone.validator';

@Component({
  selector: 'app-edit-customer-dialog',
  imports: [
    DialogShell,
    ReactiveFormsModule,
    MatDialogModule,
    MatFormFieldModule,
    MatInputModule,
    MatButtonModule,
    MatProgressSpinnerModule,
  ],
  templateUrl: './edit-customer-dialog.html',
  styleUrl: './edit-customer-dialog.scss',
})
export class EditCustomerDialog {
  private readonly customer = inject<CustomerModel>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject(MatDialogRef<EditCustomerDialog>);
  private readonly customersService = inject(CustomersService);
  private readonly snackBar = inject(MatSnackBar);

  protected readonly isSaving = signal(false);

  readonly form = new FormGroup({
    name: new FormControl<string>(this.customer.name, {
      nonNullable: true,
      validators: Validators.required,
    }),
    email: new FormControl<string>(this.customer.email ?? '', {
      nonNullable: true,
      validators: Validators.email,
    }),
    phone: new FormControl<string>(this.customer.phone ?? '', {
      nonNullable: true,
      validators: phoneValidator,
    }),
    address: new FormControl<string>(this.customer.address ?? '', {nonNullable: true}),
  });

  protected onSave(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const raw = this.form.getRawValue();
    const customer: CustomerModel = {
      id: this.customer.id,
      name: raw.name.trim(),
      email: raw.email.trim() || undefined,
      phone: raw.phone.trim() || undefined,
      address: raw.address.trim() || undefined,
    };

    this.isSaving.set(true);
    this.customersService
      .updateCustomer(this.customer.id, customer)
      .pipe(finalize(() => this.isSaving.set(false)))
      .subscribe({
        next: () => {
          this.snackBar.open('Customer updated.', 'Dismiss', { verticalPosition: 'top', duration: 3000 });
          this.dialogRef.close(true);
        },
        error: (error: HttpErrorResponse) => {
          console.error(error);
          this.snackBar.open('Could not update the customer.', 'Dismiss', { verticalPosition: 'top', duration: 3000 });
        },
      });
  }
}

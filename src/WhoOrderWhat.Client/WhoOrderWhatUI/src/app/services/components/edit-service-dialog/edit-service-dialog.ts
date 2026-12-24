import {Component, inject, signal} from '@angular/core';
import {FormControl, FormGroup, ReactiveFormsModule, Validators} from '@angular/forms';
import {finalize} from 'rxjs/operators';
import {HttpErrorResponse} from '@angular/common/http';
import {MAT_DIALOG_DATA, MatDialogModule, MatDialogRef} from '@angular/material/dialog';
import {MatFormFieldModule} from '@angular/material/form-field';
import {MatInputModule} from '@angular/material/input';
import {MatButtonModule} from '@angular/material/button';
import {MatIconModule} from '@angular/material/icon';
import {MatProgressSpinnerModule} from '@angular/material/progress-spinner';
import {MatSnackBar} from '@angular/material/snack-bar';
import {ServicesService} from '../../services/services-service';
import {ServiceModel} from '../../models/service.model';
import {ServiceRequestModel} from '../../models/requests/service-request.model';
import {DialogShell} from '../../../shared/dialog/dialog-shell/dialog-shell';

@Component({
  selector: 'app-edit-service-dialog',
  imports: [
    DialogShell,
    ReactiveFormsModule,
    MatDialogModule,
    MatFormFieldModule,
    MatInputModule,
    MatButtonModule,
    MatIconModule,
    MatProgressSpinnerModule,
  ],
  templateUrl: './edit-service-dialog.html',
  styleUrl: './edit-service-dialog.scss',
})
export class EditServiceDialog {
  private readonly service = inject<ServiceModel>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject(MatDialogRef<EditServiceDialog>);
  private readonly servicesService = inject(ServicesService);
  private readonly snackBar = inject(MatSnackBar);

  protected readonly isSaving = signal(false);

  readonly form = new FormGroup({
    name: new FormControl<string>(this.service.name, {
      nonNullable: true,
      validators: Validators.required,
    }),
    price: new FormControl<number>(this.service.price, {
      nonNullable: true,
      validators: [Validators.required, Validators.min(0)],
    }),
  });

  /** Nudges a numeric control by `delta`, clamped to `min` (used by the +/- stepper buttons). */
  protected step(control: FormControl<number>, delta: number, min: number): void {
    const next = Math.max(min, Math.round(((control.value || 0) + delta) * 100) / 100);
    control.setValue(next);
    control.markAsDirty();
  }

  protected onSave(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const raw = this.form.getRawValue();
    const service: ServiceRequestModel = {
      name: raw.name.trim(),
      price: raw.price,
      // Status isn't edited here — it's toggled from the services table.
      status: this.service.status,
    };

    this.isSaving.set(true);
    this.servicesService
      .updateService(this.service.id, service)
      .pipe(finalize(() => this.isSaving.set(false)))
      .subscribe({
        next: () => {
          this.snackBar.open('Service updated.', 'Dismiss', { verticalPosition: 'top', duration: 3000 });
          this.dialogRef.close(true);
        },
        error: (error: HttpErrorResponse) => {
          console.error(error);
          this.snackBar.open('Could not update the service.', 'Dismiss', { verticalPosition: 'top', duration: 3000 });
        },
      });
  }
}

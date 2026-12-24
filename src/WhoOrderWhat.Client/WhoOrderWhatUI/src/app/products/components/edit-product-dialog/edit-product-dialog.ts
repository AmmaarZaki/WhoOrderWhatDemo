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
import {ProductsService} from '../../services/products-service';
import {ProductModel} from '../../models/product.model';
import {DialogShell} from '../../../shared/dialog/dialog-shell/dialog-shell';

@Component({
  selector: 'app-edit-product-dialog',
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
  templateUrl: './edit-product-dialog.html',
  styleUrl: './edit-product-dialog.scss',
})
export class EditProductDialog {
  private readonly product = inject<ProductModel>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject(MatDialogRef<EditProductDialog>);
  private readonly productsService = inject(ProductsService);
  private readonly snackBar = inject(MatSnackBar);

  protected readonly isSaving = signal(false);

  readonly form = new FormGroup({
    name: new FormControl<string>(this.product.name, {
      nonNullable: true,
      validators: Validators.required,
    }),
    price: new FormControl<number>(this.product.price, {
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
    const product: ProductModel = {
      id: this.product.id,
      name: raw.name.trim(),
      price: raw.price,
      // Status isn't edited here — it's toggled from the products table.
      status: this.product.status,
    };

    this.isSaving.set(true);
    this.productsService
      .updateProduct(this.product.id, product)
      .pipe(finalize(() => this.isSaving.set(false)))
      .subscribe({
        next: () => {
          this.snackBar.open('Product updated.', 'Dismiss', { verticalPosition: 'top', duration: 3000 });
          this.dialogRef.close(true);
        },
        error: (error: HttpErrorResponse) => {
          console.error(error);
          this.snackBar.open('Could not update the product.', 'Dismiss', { verticalPosition: 'top', duration: 3000 });
        },
      });
  }
}

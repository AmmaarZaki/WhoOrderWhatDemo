import { Component, computed, inject, input, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { AppCurrencyPipe } from '../../shared/currency/app-currency.pipe';
import { FormArray, FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { HttpErrorResponse } from '@angular/common/http';
import { finalize } from 'rxjs/operators';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSnackBar } from '@angular/material/snack-bar';
import { toSignal } from '@angular/core/rxjs-interop';
import { OrderModel } from '../../orders/models/order.model';
import { WorkspaceService } from '../../workspace/services/workspace-service';
import { ExtraCostRequestModel } from '../models/requests/extra-cost-request.model';
import { DocumentsService } from '../services/documents-service';

/** One user-added extra cost row (e.g. shipping or tax). */
type ExtraCostForm = FormGroup<{
  name: FormControl<string>;
  price: FormControl<number>;
}>;

/**
 * The body of the Invoice dialog: a preview of the document and an editor for
 * additional costs that add to the total. The hosting dialog renders the generate / download
 * actions in its footer and drives them through this panel's public API.
 */
@Component({
  selector: 'app-document-panel',
  imports: [
    AppCurrencyPipe,
    DatePipe,
    ReactiveFormsModule,
    MatButtonModule,
    MatIconModule,
    MatFormFieldModule,
    MatInputModule,
  ],
  templateUrl: './document-panel.html',
  styleUrl: './document-panel.scss',
})
export class DocumentPanel {
  private readonly documentsService = inject(DocumentsService);
  private readonly snackBar = inject(MatSnackBar);

  /**
   * The last generated PDF, keyed by the extra-costs it was built from. Reused so a repeat action
   * (notably Share) can run synchronously — Web Share needs the click's user activation, which the
   * async generate call would otherwise consume.
   */
  private cachedPdf: { signature: string; blob: Blob } | null = null;

  readonly order = input.required<OrderModel>();

  /** The demo bakery is the seller. */
  protected readonly seller = inject(WorkspaceService).workspace()?.business;

  readonly isGenerating = signal(false);

  // Widens to "& Time" only when a service is present (services carry a time; products a date).
  protected readonly deliveryHeader = computed(() =>
    this.order().solutions.length > 0 ? 'Delivery Date & Time' : 'Delivery Date',
  );

  protected readonly form = new FormGroup({
    extras: new FormArray<ExtraCostForm>([]),
  });

  /** Live form snapshot so the totals stay reactive (this app is zoneless). */
  private readonly formValue = toSignal(this.form.valueChanges, {
    initialValue: this.form.getRawValue(),
  });

  protected readonly extrasTotal = computed(() => {
    this.formValue();
    return this.extras.controls.reduce((sum, cost) => sum + (cost.controls.price.value || 0), 0);
  });

  protected readonly grandTotal = computed(() => this.order().totalPrice + this.extrasTotal());

  protected get extras(): FormArray<ExtraCostForm> {
    return this.form.controls.extras;
  }

  protected addExtraCost(): void {
    this.extras.push(
      new FormGroup({
        name: new FormControl('', { nonNullable: true, validators: Validators.required }),
        price: new FormControl(0, {
          nonNullable: true,
          validators: [Validators.required, Validators.min(0)],
        }),
      }),
    );
  }

  protected removeExtraCost(index: number): void {
    this.extras.removeAt(index);
  }

  /** Nudges the price control by `delta`, clamped at 0 (used by the +/- steppers). */
  protected step(control: FormControl<number>, delta: number): void {
    const next = Math.max(0, Math.round(((control.value || 0) + delta) * 100) / 100);
    control.setValue(next);
    control.markAsDirty();
  }

  public download(): void {
    this.produce((blob, filename) => {
      this.saveBlob(blob, filename);
      this.openBlob(blob);
    });
  }

  public share(): void {
    this.produce((blob, filename) => {
      const file = new File([blob], filename, { type: 'application/pdf' });

      if (!navigator.canShare || !navigator.canShare({ files: [file] })) {
        this.snackBar.open('Sharing is not supported on this device.', 'Dismiss', { verticalPosition: 'top', duration: 3000 });
        return;
      }

      navigator
        .share({ title: filename, text: 'Please review the attached document', files: [file] })
        .catch((error: unknown) => {
          // The user dismissing the share sheet rejects with AbortError — that's not an error.
          if (error instanceof DOMException && error.name === 'AbortError') {
            return;
          }
          // Otherwise (e.g. the user activation was lost during a slow generate) prompt a retry;
          // the PDF is now cached, so the next Share runs synchronously and succeeds.
          this.snackBar.open('Could not open the share dialog. Please try again.', 'Dismiss', { verticalPosition: 'top', duration: 3000 });
        });
    });
  }

  private produce(deliver: (blob: Blob, filename: string) => void): void {
    if (this.extras.invalid) {
      this.extras.markAllAsTouched();
      return;
    }

    const order = this.order();
    const extraCosts: ExtraCostRequestModel[] = this.extras.getRawValue().map((cost) => ({
      name: cost.name.trim(),
      price: cost.price,
    }));

    const filename = `invoice-${order.number}.pdf`;

    // Serve the cached PDF synchronously when the inputs are unchanged, so Share keeps the
    // click's user activation (and repeat actions skip a redundant round-trip).
    const signature = JSON.stringify(extraCosts);
    if (this.cachedPdf?.signature === signature) {
      deliver(this.cachedPdf.blob, filename);
      return;
    }

    this.isGenerating.set(true);
    this.documentsService
      .generateInvoice(order.id, extraCosts)
      .pipe(finalize(() => this.isGenerating.set(false)))
      .subscribe({
        next: (blob) => {
          this.cachedPdf = { signature, blob };
          deliver(blob, filename);
        },
        error: (error: HttpErrorResponse) => {
          console.error(error);
          this.snackBar.open(
            'Could not generate the invoice.',
            'Dismiss',
            { verticalPosition: 'top', duration: 3000 },
          );
        },
      });
  }

  private openBlob(blob: Blob): void {
    const url = URL.createObjectURL(blob);
    const link = document.createElement('a');
    link.href = url;
    link.target = '_blank';
    link.rel = 'noopener';
    link.click();
    setTimeout(() => URL.revokeObjectURL(url), 10_000);
  }

  private saveBlob(blob: Blob, filename: string): void {
    const url = URL.createObjectURL(blob);
    const link = document.createElement('a');
    link.href = url;
    link.download = filename;
    link.click();
    setTimeout(() => URL.revokeObjectURL(url), 10_000);
  }
}

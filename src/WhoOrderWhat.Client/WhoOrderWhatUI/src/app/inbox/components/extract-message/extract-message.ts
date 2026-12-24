import { Component, ElementRef, computed, inject, output, signal, viewChild } from '@angular/core';
import { MatInputModule } from '@angular/material/input';
import { MatFormFieldModule } from '@angular/material/form-field';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { firstValueFrom } from 'rxjs';
import { OrdersService } from '../../../orders/services/orders-service';
import { errorDetail } from '../../../shared/http/error-detail';
import { TurnstileService } from '../../../workspace/services/turnstile-service';
import { WorkspaceService } from '../../../workspace/services/workspace-service';
import { EXAMPLE_CONVERSATIONS } from '../../models/example-conversations';
import { ExtractedOrderModel } from '../../models/representations/extracted-order.model';

/** Matches the server's limit, which keeps the cost of one extraction small. */
const MAX_LENGTH = 1000;

@Component({
  selector: 'app-extract-message',
  imports: [
    MatFormFieldModule,
    MatInputModule,
    ReactiveFormsModule,
    MatButtonModule,
    MatCardModule,
    MatProgressSpinnerModule,
  ],
  templateUrl: './extract-message.html',
  styleUrl: './extract-message.scss',
})
export class ExtractMessage {
  /** Emits the structured order (customer, products, services) returned by the backend AI. */
  public readonly extracted = output<ExtractedOrderModel>();

  protected readonly isLoading = signal(false);
  protected readonly errorMessage = signal<string | null>(null);
  protected readonly examples = EXAMPLE_CONVERSATIONS;
  protected readonly maxLength = MAX_LENGTH;

  private readonly formBuilder = inject(FormBuilder);
  private readonly ordersService = inject(OrdersService);
  private readonly turnstileService = inject(TurnstileService);
  private readonly workspaceService = inject(WorkspaceService);
  private readonly conversation = viewChild.required<ElementRef<HTMLTextAreaElement>>('conversation');
  private readonly botCheck = viewChild.required<ElementRef<HTMLElement>>('botCheck');

  protected readonly workspace = this.workspaceService.workspace;
  protected readonly limitReached = computed(() => this.workspace()?.extractionsRemaining === 0);

  readonly form = this.formBuilder.nonNullable.group({
    conversationText: ['', [Validators.required, Validators.maxLength(MAX_LENGTH)]],
  });

  protected onClear(): void {
    this.form.reset();
    this.errorMessage.set(null);
  }

  protected useExample(text: string): void {
    this.form.controls.conversationText.setValue(text);
    this.errorMessage.set(null);
    // The box is above the examples and may be off screen on a phone.
    this.conversation().nativeElement.scrollIntoView?.({ behavior: 'smooth', block: 'center' });
  }

  protected async onExtractMessage(): Promise<void> {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.isLoading.set(true);
    this.errorMessage.set(null);

    try {
      const siteKey = this.workspace()?.turnstileSiteKey;
      const token = siteKey
        ? await this.turnstileService.getToken(siteKey, this.botCheck().nativeElement)
        : null;
      const request = { conversationText: this.form.controls.conversationText.value };
      this.extracted.emit(await firstValueFrom(this.ordersService.extractOrders(request, token)));
    } catch (error) {
      console.error(error);
      this.errorMessage.set(
        errorDetail(error, 'Could not extract the order. Please check the conversation and try again.'),
      );
    } finally {
      this.isLoading.set(false);
      this.workspaceService.refresh();
    }
  }
}

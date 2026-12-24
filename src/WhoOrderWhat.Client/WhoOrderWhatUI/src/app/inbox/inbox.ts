import { Component, ElementRef, signal, viewChild } from '@angular/core';
import { ExtractMessage } from './components/extract-message/extract-message';
import { CreateOrder } from './components/create-order/create-order';
import { ExtractedOrderModel } from './models/representations/extracted-order.model';

@Component({
  selector: 'app-inbox',
  imports: [ExtractMessage, CreateOrder],
  templateUrl: './inbox.html',
  styleUrl: './inbox.scss',
})
export class Inbox {
  protected readonly extractedOrder = signal<ExtractedOrderModel | null>(null);
  private readonly review = viewChild.required('review', { read: ElementRef<HTMLElement> });

  protected onExtracted(order: ExtractedOrderModel): void {
    this.extractedOrder.set(order);
    // The result fills in a form below the fold, so bring it into view.
    this.review().nativeElement.scrollIntoView?.({ behavior: 'smooth', block: 'start' });
  }
}

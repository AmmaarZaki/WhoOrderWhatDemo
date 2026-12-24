import { Component, inject } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogModule } from '@angular/material/dialog';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { OrderModel } from '../../orders/models/order.model';
import { DialogShell } from '../../shared/dialog/dialog-shell/dialog-shell';
import { DocumentPanel } from '../document-panel/document-panel';

@Component({
  selector: 'app-invoice-dialog',
  imports: [DialogShell, DocumentPanel, MatDialogModule, MatButtonModule, MatIconModule, MatProgressSpinnerModule],
  templateUrl: './invoice-dialog.html',
  styleUrl: './invoice-dialog.scss',
})
export class InvoiceDialog {
  protected readonly order = inject<OrderModel>(MAT_DIALOG_DATA);
}

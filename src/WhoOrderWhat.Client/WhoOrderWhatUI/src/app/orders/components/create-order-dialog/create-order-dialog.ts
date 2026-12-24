import {Component, inject} from '@angular/core';
import {MatDialogRef} from '@angular/material/dialog';
import {CreateOrder} from '../../../inbox/components/create-order/create-order';
import {DialogShell} from '../../../shared/dialog/dialog-shell/dialog-shell';

@Component({
  selector: 'app-create-order-dialog',
  imports: [DialogShell, CreateOrder],
  templateUrl: './create-order-dialog.html',
  styleUrl: './create-order-dialog.scss',
})
export class CreateOrderDialog {
  protected readonly dialogRef = inject(MatDialogRef<CreateOrderDialog>);
}

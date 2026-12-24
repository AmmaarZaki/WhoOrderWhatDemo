import {Component, inject, input} from '@angular/core';
import {MatDialogModule, MatDialogRef} from '@angular/material/dialog';
import {MatButtonModule} from '@angular/material/button';
import {MatIconModule} from '@angular/material/icon';

@Component({
  selector: 'app-dialog-shell',
  imports: [MatDialogModule, MatButtonModule, MatIconModule],
  templateUrl: 'dialog-shell.html',
  styleUrls: ['dialog-shell.scss'],
})
export class DialogShell {
  readonly title = input<string>('');

  protected readonly dialogRef = inject(MatDialogRef);
}

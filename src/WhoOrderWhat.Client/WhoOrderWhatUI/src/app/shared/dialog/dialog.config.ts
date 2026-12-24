import {MatDialogConfig} from '@angular/material/dialog';

export const APP_DIALOG_CONFIG: MatDialogConfig = {
  width: '900px',
  maxWidth: '95vw',
  // Cap to the *dynamic* viewport height so the dialog always leaves a gap from the
  // top/bottom edges (dvh accounts for the mobile browser's address bar). Combined with
  // the scrolling content region (dialog-shell.scss), this keeps the footer actions
  // on-screen even when the body is long.
  maxHeight: '92dvh',
  autoFocus: false,
  panelClass: 'app-dialog',
};

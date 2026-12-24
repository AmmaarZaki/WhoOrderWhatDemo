import {Component, effect, inject, OnInit, signal, viewChild} from '@angular/core';
import { finalize } from 'rxjs/operators';
import { MatTableDataSource, MatTableModule } from '@angular/material/table';
import { MatPaginator, MatPaginatorModule } from '@angular/material/paginator';
import { MatSort, MatSortModule } from '@angular/material/sort';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog, MatDialogModule } from '@angular/material/dialog';
import { CustomersService } from './services/customers-service';
import { CustomerModel } from './models/customer.model';
import { CreateCustomerDialog } from './components/create-customer-dialog/create-customer-dialog';
import { EditCustomerDialog } from './components/edit-customer-dialog/edit-customer-dialog';
import { APP_DIALOG_CONFIG } from '../shared/dialog/dialog.config';

@Component({
  selector: 'app-customers',
  imports: [
    MatTableModule,
    MatPaginatorModule,
    MatSortModule,
    MatFormFieldModule,
    MatInputModule,
    MatIconModule,
    MatProgressBarModule,
    MatButtonModule,
    MatDialogModule,
  ],
  templateUrl: './customers.html',
  styleUrl: './customers.scss',
})
export class Customers implements OnInit {
  private readonly customersService = inject(CustomersService);
  private readonly dialog = inject(MatDialog);

  private readonly dialogConfig = { ...APP_DIALOG_CONFIG, width: '500px' };

  private readonly paginator = viewChild(MatPaginator);
  private readonly sort = viewChild(MatSort);

  protected readonly dataSource = new MatTableDataSource<CustomerModel>([]);
  protected readonly rowCount = signal(0);
  protected readonly filterText = signal('');
  protected readonly isLoading = signal(true);
  protected readonly hasError = signal(false);
  protected readonly columns = ['name', 'email', 'phone', 'address'] as const;

  public ngOnInit() {
    this.load();
  }

  constructor() {
    this.dataSource.filterPredicate = (customer, filter) =>
      [customer.name, customer.email, customer.phone, customer.address]
        .filter(Boolean)
        .join(' ')
        .toLowerCase()
        .includes(filter);

    this.dataSource.sortingDataAccessor = (customer, columnId) => {
      switch (columnId) {
        case 'name':
          return customer.name.toLowerCase();
        case 'email':
          return (customer.email ?? '').toLowerCase();
        case 'phone':
          return customer.phone ?? '';
        case 'address':
          return customer.address ?? '';
        default:
          return '';
      }
    };

    // The table lives inside an @if, so wire up paginator/sort once they render.
    effect(() => {
      this.dataSource.paginator = this.paginator() ?? null;
      this.dataSource.sort = this.sort() ?? null;
    });
  }

  protected load(): void {
    this.isLoading.set(true);
    this.hasError.set(false);
    this.customersService
      .getCustomers()
      .pipe(finalize(() => this.isLoading.set(false)))
      .subscribe({
        next: (customers) => {
          this.dataSource.data = customers;
          this.rowCount.set(customers.length);
        },
        error: () => this.hasError.set(true),
      });
  }

  protected applyFilter(event: Event): void {
    const value = (event.target as HTMLInputElement).value;
    this.filterText.set(value.trim());
    this.dataSource.filter = value.trim().toLowerCase();
    this.dataSource.paginator?.firstPage();
  }

  /** Opens the create-customer dialog; reloads the table when a customer was added. */
  protected openCreate(): void {
    this.dialog
      .open(CreateCustomerDialog, this.dialogConfig)
      .afterClosed()
      .subscribe((created: boolean) => {
        if (created) {
          this.load();
        }
      });
  }

  /** Opens the edit dialog for a row; reloads the table when the customer was updated. */
  protected openEdit(customer: CustomerModel): void {
    this.dialog
      .open(EditCustomerDialog, { ...this.dialogConfig, data: customer })
      .afterClosed()
      .subscribe((updated: boolean) => {
        if (updated) {
          this.load();
        }
      });
  }
}

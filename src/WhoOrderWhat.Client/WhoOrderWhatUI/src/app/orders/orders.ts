import { Component, effect, inject, OnInit, signal, viewChild } from '@angular/core';
import { CurrencyPipe, DatePipe } from '@angular/common';
import { debounceTime, finalize, groupBy, mergeMap } from 'rxjs/operators';
import { Subject } from 'rxjs';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatTableDataSource, MatTableModule } from '@angular/material/table';
import { MatPaginator, MatPaginatorModule } from '@angular/material/paginator';
import { MatSort, MatSortModule } from '@angular/material/sort';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatButtonModule } from '@angular/material/button';
import { MatTooltipModule } from '@angular/material/tooltip';
import { MatDialog, MatDialogModule } from '@angular/material/dialog';
import { MatMenuModule } from '@angular/material/menu';
import { MatSnackBar } from '@angular/material/snack-bar';
import { OrdersService } from './services/orders-service';
import { OrderModel } from './models/order.model';
import { OrderStatus } from './enums/order-status.enum';
import { EditOrderDialog } from './components/edit-order-dialog/edit-order-dialog';
import { CreateOrderDialog } from './components/create-order-dialog/create-order-dialog';
import { InvoiceDialog } from '../documents/invoice-dialog/invoice-dialog';
import { APP_DIALOG_CONFIG } from '../shared/dialog/dialog.config';
import { AppCurrencyPipe, CURRENCY_CODE } from '../shared/currency/app-currency.pipe';

@Component({
  selector: 'app-orders',
  imports: [
    AppCurrencyPipe,
    DatePipe,
    MatTableModule,
    MatPaginatorModule,
    MatSortModule,
    MatFormFieldModule,
    MatInputModule,
    MatButtonModule,
    MatIconModule,
    MatProgressBarModule,
    MatTooltipModule,
    MatDialogModule,
    MatMenuModule,
  ],
  providers: [CurrencyPipe, DatePipe],
  templateUrl: './orders.html',
  styleUrl: './orders.scss',
})
export class Orders implements OnInit {
  private readonly ordersService = inject(OrdersService);
  private readonly dialog = inject(MatDialog);
  private readonly snackBar = inject(MatSnackBar);
  private readonly currencyPipe = inject(CurrencyPipe);
  private readonly datePipe = inject(DatePipe);

  /** Status-pill clicks, debounced per order so rapid clicks make a single backend call. */
  private readonly statusClicks = new Subject<OrderModel>();

  private readonly paginator = viewChild(MatPaginator);
  private readonly sort = viewChild(MatSort);

  protected readonly dataSource = new MatTableDataSource<OrderModel>([]);
  protected readonly rowCount = signal(0);
  protected readonly filterText = signal('');
  protected readonly isLoading = signal(true);
  protected readonly hasError = signal(false);
  protected readonly columns = [
    'number',
    'customer',
    'products',
    'deliveryDate',
    'totalPrice',
    'orderDate',
    'status',
  ] as const;

  public ngOnInit(): void {
    this.load();
  }

  constructor() {
    // Filter across every displayed value, including nested + computed columns.
    this.dataSource.filterPredicate = (order, filter) =>
      [
        `#${order.number}`,
        order.customer.name,
        this.lineItemsText(order),
        this.formatCurrency(order.totalPrice),
        this.statusLabel(order.status),
        this.formatDate(order.orderDate),
        [
          ...order.products.map((product) => this.formatDate(product.deliveryDate)),
          ...order.solutions.map((service) => this.formatDateTime(service.deliveryDate)),
        ].join(' '),
      ]
        .join(' ')
        .toLowerCase()
        .includes(filter);

    // Sort by the displayed value rather than the raw property for nested/computed columns.
    this.dataSource.sortingDataAccessor = (order, columnId) => {
      switch (columnId) {
        case 'number':
          return order.number;
        case 'customer':
          return order.customer.name.toLowerCase();
        case 'products':
          return this.lineItemsText(order).toLowerCase();
        case 'totalPrice':
          return order.totalPrice;
        case 'status':
          return this.statusLabel(order.status).toLowerCase();
        case 'orderDate':
          return new Date(order.orderDate).getTime();
        case 'deliveryDate':
          return this.deliveryDate(order)?.getTime() ?? 0;
        default:
          return '';
      }
    };

    // The table lives inside an @if, so wire up paginator/sort once they render.
    effect(() => {
      this.dataSource.paginator = this.paginator() ?? null;
      this.dataSource.sort = this.sort() ?? null;
    });

    // Persist a status change 2s after the last click, debounced per order id so a burst of
    // clicks on the same row results in a single call carrying the final status.
    this.statusClicks
      .pipe(
        groupBy((order) => order.id),
        mergeMap((clicks) => clicks.pipe(debounceTime(2000))),
        takeUntilDestroyed(),
      )
      .subscribe((order) => this.commitStatus(order));
  }

  protected load(): void {
    this.isLoading.set(true);
    this.hasError.set(false);
    this.ordersService
      .getOrders()
      .pipe(finalize(() => this.isLoading.set(false)))
      .subscribe({
        next: (orders) => {
          this.dataSource.data = orders;
          this.rowCount.set(orders.length);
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

  /** Opens the create-order dialog; reloads the table when a new order was created. */
  protected openCreate(): void {
    this.dialog
      .open(CreateOrderDialog, { ...APP_DIALOG_CONFIG })
      .afterClosed()
      .subscribe((created: boolean) => {
        if (created) {
          this.load();
        }
      });
  }

  /** Opens the edit dialog for a row; reloads the table when the order was updated. */
  protected openEdit(order: OrderModel): void {
    this.dialog
      .open(EditOrderDialog, { ...APP_DIALOG_CONFIG, data: order })
      .afterClosed()
      .subscribe((updated: boolean) => {
        if (updated) {
          this.load();
        }
      });
  }

  /** Opens the invoice document dialog for a row. */
  protected openInvoice(order: OrderModel): void {
    this.dialog.open(InvoiceDialog, { ...APP_DIALOG_CONFIG, data: order });
  }

  /** Maps the numeric OrderStatus enum to its display name. */
  protected statusLabel(status: OrderStatus): string {
    return OrderStatus[status] ?? String(status);
  }

  /**
   * Advances the order's status (Pending → Completed → Returned → Cancelled → Pending) with an optimistic
   * UI update. The backend call is debounced (see the constructor) so rapid clicks send once.
   */
  protected cycleStatus(order: OrderModel): void {
    order.status = this.nextStatus(order.status);
    this.statusClicks.next(order);
  }

  private nextStatus(status: OrderStatus): OrderStatus {
    switch (status) {
      case OrderStatus.Pending:
        return OrderStatus.Completed;
      case OrderStatus.Completed:
        return OrderStatus.Returned;
      case OrderStatus.Returned:
        return OrderStatus.Cancelled;
      default:
        return OrderStatus.Pending;
    }
  }

  private commitStatus(order: OrderModel): void {
    this.ordersService.updateOrderStatus(order.id, order.status).subscribe({
      error: () => {
        this.snackBar.open('Could not update the order status.', 'Dismiss', { verticalPosition: 'top', duration: 3000 });
        this.load();
      },
    });
  }

  /** Delivery date formatted for the cell, or an em dash when the order has no products. */
  protected deliveryLabel(order: OrderModel): string {
    const date = this.deliveryDate(order);
    return date ? this.formatDate(date) : '—';
  }

  /**
   * Show delivery per-line (one row per product/service) when the dates differ, or whenever the
   * order has services — so each service's date & time is visible rather than collapsed to one date.
   */
  protected splitDelivery(order: OrderModel): boolean {
    return this.hasMixedDelivery(order) || order.solutions.length > 0;
  }

  /** True when the order's products/services don't all share the same delivery date. */
  protected hasMixedDelivery(order: OrderModel): boolean {
    const labels = new Set(
      [...order.products, ...order.solutions]
        .map((line) => this.formatDate(line.deliveryDate))
        .filter((label) => label !== ''),
    );
    return labels.size > 1;
  }

  /** "Red pen x2 Install" — mirrors the pill text (products carry a quantity, services don't). */
  private lineItemsText(order: OrderModel): string {
    const products = order.products.map((product) => `${product.name} x${product.quantity}`);
    const services = order.solutions.map((service) => service.name);
    return [...products, ...services].join(' ');
  }

  /** Earliest delivery date across the order's products and services. */
  private deliveryDate(order: OrderModel): Date | null {
    const times = [...order.products, ...order.solutions]
      .map((line) => new Date(line.deliveryDate).getTime())
      .filter((time) => !Number.isNaN(time));
    return times.length ? new Date(Math.min(...times)) : null;
  }

  private formatCurrency(value: number): string {
    return this.currencyPipe.transform(value, CURRENCY_CODE) ?? '';
  }

  protected formatDate(value: string | Date | null): string {
    return value ? (this.datePipe.transform(value, 'dd/MM/yyyy') ?? '') : '';
  }

  /** Date + time (12-hour with AM/PM) — used for service delivery, which carries a specific time. */
  protected formatDateTime(value: string | Date | null): string {
    return value ? (this.datePipe.transform(value, 'dd/MM/yyyy - h:mm a') ?? '') : '';
  }
}

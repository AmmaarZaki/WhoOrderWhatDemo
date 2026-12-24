import {Component, effect, inject, OnInit, signal, viewChild} from '@angular/core';
import {AppCurrencyPipe} from '../shared/currency/app-currency.pipe';
import {debounceTime, finalize, groupBy, mergeMap} from 'rxjs/operators';
import {Subject} from 'rxjs';
import {takeUntilDestroyed} from '@angular/core/rxjs-interop';
import {MatTableDataSource, MatTableModule} from '@angular/material/table';
import {MatPaginator, MatPaginatorModule} from '@angular/material/paginator';
import {MatSort, MatSortModule} from '@angular/material/sort';
import {MatFormFieldModule} from '@angular/material/form-field';
import {MatInputModule} from '@angular/material/input';
import {MatIconModule} from '@angular/material/icon';
import {MatProgressBarModule} from '@angular/material/progress-bar';
import {ProductsService} from './services/products-service';
import {ProductModel} from './models/product.model';
import {ProductStatus} from './enums/product-status.enum';
import {MatButtonModule} from '@angular/material/button';
import {MatDialog, MatDialogModule} from '@angular/material/dialog';
import {MatSnackBar} from '@angular/material/snack-bar';
import {MatTooltipModule} from '@angular/material/tooltip';
import {APP_DIALOG_CONFIG} from '../shared/dialog/dialog.config';
import {CreateProductDialog} from './components/create-product-dialog/create-product-dialog';
import {EditProductDialog} from './components/edit-product-dialog/edit-product-dialog';

@Component({
  selector: 'app-products',
  imports: [
    AppCurrencyPipe,
    MatTableModule,
    MatPaginatorModule,
    MatSortModule,
    MatFormFieldModule,
    MatInputModule,
    MatIconModule,
    MatProgressBarModule,
    MatButtonModule,
    MatDialogModule,
    MatTooltipModule,
  ],
  templateUrl: './products.html',
  styleUrl: './products.scss',
})
export class Products implements OnInit {
  private readonly paginator = viewChild(MatPaginator);
  private readonly sort = viewChild(MatSort);

  protected readonly rowCount = signal(0);
  protected readonly filterText = signal('');
  protected readonly isLoading = signal(true);
  protected readonly hasError = signal(false);

  protected readonly dataSource = new MatTableDataSource<ProductModel>([]);
  protected readonly columns = ['name', 'price', 'status'] as const;
  private readonly dialogConfig = {...APP_DIALOG_CONFIG, width: '500px'};

  private readonly productsService = inject(ProductsService);
  private readonly dialog = inject(MatDialog);
  private readonly snackBar = inject(MatSnackBar);

  /** Status-pill clicks, debounced per product so rapid clicks make a single backend call. */
  private readonly statusClicks = new Subject<ProductModel>();

  public ngOnInit() {
    this.load();
  }

  constructor() {
    this.dataSource.filterPredicate = (product, filter) =>
      [product.name, this.statusLabel(product.status)]
        .join(' ')
        .toLowerCase()
        .includes(filter);

    this.dataSource.sortingDataAccessor = (product, columnId) => {
      switch (columnId) {
        case 'name':
          return product.name.toLowerCase();
        case 'price':
          return product.price;
        case 'status':
          return product.status;
        default:
          return '';
      }
    };

    // The table lives inside an @if, so wire up paginator/sort once they render.
    effect(() => {
      this.dataSource.paginator = this.paginator() ?? null;
      this.dataSource.sort = this.sort() ?? null;
    });

    // Persist a status change 2s after the last click, debounced per product id so a burst of
    // clicks on the same row results in a single call carrying the final status.
    this.statusClicks
      .pipe(
        groupBy((product) => product.id),
        mergeMap((clicks) => clicks.pipe(debounceTime(2000))),
        takeUntilDestroyed(),
      )
      .subscribe((product) => this.commitStatus(product));
  }

  protected load(): void {
    this.isLoading.set(true);
    this.hasError.set(false);
    this.productsService
      .getProducts()
      .pipe(finalize(() => this.isLoading.set(false)))
      .subscribe({
        next: (products) => {
          this.dataSource.data = products;
          this.rowCount.set(products.length);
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

  /** Maps the numeric ProductStatus enum to its display name. */
  protected statusLabel(status: ProductStatus): string {
    return ProductStatus[status] ?? String(status);
  }

  /**
   * Toggles the product status (Active ↔ Inactive) with an optimistic UI update. The backend
   * call is debounced (see the constructor) so rapid clicks send once.
   */
  protected cycleStatus(product: ProductModel): void {
    product.status = this.nextStatus(product.status);
    this.statusClicks.next(product);
  }

  private nextStatus(status: ProductStatus): ProductStatus {
    return status === ProductStatus.Active ? ProductStatus.Inactive : ProductStatus.Active;
  }

  private commitStatus(product: ProductModel): void {
    this.productsService.updateProductStatus(product.id, product.status).subscribe({
      error: () => {
        this.snackBar.open('Could not update the product status.', 'Dismiss', { verticalPosition: 'top', duration: 3000 });
        this.load();
      },
    });
  }

  protected openCreate(): void {
    this.dialog
      .open(CreateProductDialog, this.dialogConfig)
      .afterClosed()
      .subscribe((created: boolean) => {
        if (created) {
          this.load();
        }
      });
  }

  protected openEdit(product: ProductModel): void {
    this.dialog
      .open(EditProductDialog, {...this.dialogConfig, data: product})
      .afterClosed()
      .subscribe((updated: boolean) => {
        if (updated) {
          this.load();
        }
      });
  }
}

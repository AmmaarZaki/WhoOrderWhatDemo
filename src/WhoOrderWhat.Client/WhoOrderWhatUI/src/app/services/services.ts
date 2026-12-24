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
import {ServicesService} from './services/services-service';
import {ServiceModel} from './models/service.model';
import {ServiceStatus} from './enums/service-status.enum';
import {MatButtonModule} from '@angular/material/button';
import {MatDialog, MatDialogModule} from '@angular/material/dialog';
import {MatSnackBar} from '@angular/material/snack-bar';
import {MatTooltipModule} from '@angular/material/tooltip';
import {APP_DIALOG_CONFIG} from '../shared/dialog/dialog.config';
import {CreateServiceDialog} from './components/create-service-dialog/create-service-dialog';
import {EditServiceDialog} from './components/edit-service-dialog/edit-service-dialog';

@Component({
  selector: 'app-services',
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
  templateUrl: './services.html',
  styleUrl: './services.scss',
})
export class Services implements OnInit {
  private readonly paginator = viewChild(MatPaginator);
  private readonly sort = viewChild(MatSort);

  protected readonly rowCount = signal(0);
  protected readonly filterText = signal('');
  protected readonly isLoading = signal(true);
  protected readonly hasError = signal(false);

  protected readonly dataSource = new MatTableDataSource<ServiceModel>([]);
  protected readonly columns = ['name', 'price', 'status'] as const;
  private readonly dialogConfig = {...APP_DIALOG_CONFIG, width: '500px'};

  private readonly servicesService = inject(ServicesService);
  private readonly dialog = inject(MatDialog);
  private readonly snackBar = inject(MatSnackBar);

  /** Status-pill clicks, debounced per service so rapid clicks make a single backend call. */
  private readonly statusClicks = new Subject<ServiceModel>();

  public ngOnInit() {
    this.load();
  }

  constructor() {
    this.dataSource.filterPredicate = (service, filter) =>
      [service.name, this.statusLabel(service.status)]
        .join(' ')
        .toLowerCase()
        .includes(filter);

    this.dataSource.sortingDataAccessor = (service, columnId) => {
      switch (columnId) {
        case 'name':
          return service.name.toLowerCase();
        case 'price':
          return service.price;
        case 'status':
          return service.status;
        default:
          return '';
      }
    };

    // The table lives inside an @if, so wire up paginator/sort once they render.
    effect(() => {
      this.dataSource.paginator = this.paginator() ?? null;
      this.dataSource.sort = this.sort() ?? null;
    });

    // Persist a status change 2s after the last click, debounced per service id so a burst of
    // clicks on the same row results in a single call carrying the final status.
    this.statusClicks
      .pipe(
        groupBy((service) => service.id),
        mergeMap((clicks) => clicks.pipe(debounceTime(2000))),
        takeUntilDestroyed(),
      )
      .subscribe((service) => this.commitStatus(service));
  }

  protected load(): void {
    this.isLoading.set(true);
    this.hasError.set(false);
    this.servicesService
      .getServices()
      .pipe(finalize(() => this.isLoading.set(false)))
      .subscribe({
        next: (services) => {
          this.dataSource.data = services;
          this.rowCount.set(services.length);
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

  /** Maps the numeric ServiceStatus enum to its display name. */
  protected statusLabel(status: ServiceStatus): string {
    return ServiceStatus[status] ?? String(status);
  }

  /**
   * Toggles the service status (Active ↔ Inactive) with an optimistic UI update. The backend
   * call is debounced (see the constructor) so rapid clicks send once.
   */
  protected cycleStatus(service: ServiceModel): void {
    service.status = this.nextStatus(service.status);
    this.statusClicks.next(service);
  }

  private nextStatus(status: ServiceStatus): ServiceStatus {
    return status === ServiceStatus.Active ? ServiceStatus.Inactive : ServiceStatus.Active;
  }

  private commitStatus(service: ServiceModel): void {
    this.servicesService.updateServiceStatus(service.id, service.status).subscribe({
      error: () => {
        this.snackBar.open('Could not update the service status.', 'Dismiss', { verticalPosition: 'top', duration: 3000 });
        this.load();
      },
    });
  }

  protected openCreate(): void {
    this.dialog
      .open(CreateServiceDialog, this.dialogConfig)
      .afterClosed()
      .subscribe((created: boolean) => {
        if (created) {
          this.load();
        }
      });
  }

  protected openEdit(service: ServiceModel): void {
    this.dialog
      .open(EditServiceDialog, {...this.dialogConfig, data: service})
      .afterClosed()
      .subscribe((updated: boolean) => {
        if (updated) {
          this.load();
        }
      });
  }
}

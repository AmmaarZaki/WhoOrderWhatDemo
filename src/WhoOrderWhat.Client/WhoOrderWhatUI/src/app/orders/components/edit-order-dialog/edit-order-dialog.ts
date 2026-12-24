import {Component, computed, inject, signal} from '@angular/core';
import {FormArray, FormControl, FormGroup, ReactiveFormsModule, Validators} from '@angular/forms';
import {finalize} from 'rxjs/operators';
import {HttpErrorResponse} from '@angular/common/http';
import {AppCurrencyPipe} from '../../../shared/currency/app-currency.pipe';
import {MAT_DIALOG_DATA, MatDialogModule, MatDialogRef} from '@angular/material/dialog';
import {MatFormFieldModule} from '@angular/material/form-field';
import {MatInputModule} from '@angular/material/input';
import {MatSelectModule} from '@angular/material/select';
import {MatDatepickerModule} from '@angular/material/datepicker';
import {MatTimepickerModule} from '@angular/material/timepicker';
import {DateAdapter, MAT_DATE_FORMATS} from '@angular/material/core';
import {MatButtonModule} from '@angular/material/button';
import {MatIconModule} from '@angular/material/icon';
import {MatProgressSpinnerModule} from '@angular/material/progress-spinner';
import {MatSnackBar} from '@angular/material/snack-bar';
import {toSignal} from '@angular/core/rxjs-interop';
import {OrdersService} from '../../services/orders-service';
import {OrderModel} from '../../models/order.model';
import {OrderStatus} from '../../enums/order-status.enum';
import {UpdateOrderRequestModel} from '../../models/requests/update-order-request.model';
import {ProductOrderRequestModel} from '../../../products/models/requests/product-order-request.model';
import {ProductModel, ProductOrderModel} from '../../../products/models/product.model';
import {ProductStatus} from '../../../products/enums/product-status.enum';
import {ProductsService} from '../../../products/services/products-service';
import {ServiceOrderRequestModel} from '../../../services/models/requests/service-order-request.model';
import {ServiceModel, ServiceOrderModel} from '../../../services/models/service.model';
import {ServiceStatus} from '../../../services/enums/service-status.enum';
import {ServicesService} from '../../../services/services/services-service';
import {CustomersService} from '../../../customers/services/customers-service';
import {CustomerModel} from '../../../customers/models/customer.model';
import {CustomerRequestModel} from '../../../customers/models/requests/customer-request.model';
import {DdMmYyyyDateAdapter, DD_MM_YYYY_FORMATS} from '../../../helpers/dd-mm-yyyy-date.adapter';
import {DialogShell} from '../../../shared/dialog/dialog-shell/dialog-shell';

/** What a line's dropdown is pointing at. */
type LineKind = 'product' | 'service' | '';

/**
 * A single order line. `selection` encodes both the kind and the id as
 * "product:<id>" / "service:<id>" so products and services can share one dropdown.
 * `quantity` only applies to products (hidden and ignored for services).
 */
type OrderLineForm = FormGroup<{
  selection: FormControl<string>;
  price: FormControl<number>;
  quantity: FormControl<number>;
  deliveryDate: FormControl<Date>;
  // Time-of-day for service lines (the date comes from deliveryDate). Ignored for products.
  serviceTime: FormControl<Date>;
}>;

@Component({
  selector: 'app-edit-order-dialog',
  imports: [
    DialogShell,
    AppCurrencyPipe,
    ReactiveFormsModule,
    MatDialogModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    MatDatepickerModule,
    MatTimepickerModule,
    MatButtonModule,
    MatIconModule,
    MatProgressSpinnerModule,
  ],
  providers: [
    {provide: DateAdapter, useClass: DdMmYyyyDateAdapter},
    {provide: MAT_DATE_FORMATS, useValue: DD_MM_YYYY_FORMATS},
  ],
  templateUrl: './edit-order-dialog.html',
  styleUrl: './edit-order-dialog.scss',
})
export class EditOrderDialog {
  private readonly order = inject<OrderModel>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject(MatDialogRef<EditOrderDialog>);
  private readonly ordersService = inject(OrdersService);
  private readonly customersService = inject(CustomersService);
  private readonly productsService = inject(ProductsService);
  private readonly servicesService = inject(ServicesService);
  private readonly snackBar = inject(MatSnackBar);

  protected readonly orderNumber = this.order.number;
  protected readonly isSaving = signal(false);

  readonly form = new FormGroup({
    customerId: new FormControl<string>('', {nonNullable: true, validators: Validators.required}),
    lines: new FormArray<OrderLineForm>([]),
    status: new FormControl<OrderStatus>(OrderStatus.Pending, {nonNullable: true}),
    note: new FormControl<string>('', {nonNullable: true}),
  });

  protected readonly customers = toSignal(this.customersService.getCustomers(), {
    initialValue: [] as CustomerModel[],
  });

  protected readonly catalogue = toSignal(this.productsService.getProducts(), {
    initialValue: [] as ProductModel[],
  });

  protected readonly serviceCatalogue = toSignal(this.servicesService.getServices(), {
    initialValue: [] as ServiceModel[],
  });

  /** Live form snapshot so the template totals stay reactive (this app is zoneless). */
  private readonly formValue = toSignal(this.form.valueChanges, {
    initialValue: this.form.getRawValue(),
  });

  protected readonly orderTotal = computed(() => {
    this.formValue();
    return this.lines.controls.reduce((sum, line) => sum + this.lineAmount(line), 0);
  });

  constructor() {
    const order = this.order;
    this.form.controls.customerId.setValue(order.customer.id);
    for (const product of order.products) {
      this.lines.push(this.buildProductLine(product));
    }
    for (const service of order.solutions) {
      this.lines.push(this.buildServiceLine(service));
    }
    this.form.controls.status.setValue(order.status);
    this.form.controls.note.setValue(order.note ?? '');
  }

  protected get lines(): FormArray<OrderLineForm> {
    return this.form.controls.lines;
  }

  /** Whether a line currently points at a product, a service, or nothing yet. */
  protected lineKind(line: OrderLineForm): LineKind {
    return this.parseSelection(line.controls.selection.value).kind;
  }

  /** True when the line's selected product/service exists but is marked inactive. */
  protected isSelectionInactive(line: OrderLineForm): boolean {
    const {kind, id} = this.parseSelection(line.controls.selection.value);
    if (kind === 'product') {
      return this.findProductById(id)?.status === ProductStatus.Inactive;
    }
    if (kind === 'service') {
      return this.findServiceById(id)?.status === ServiceStatus.Inactive;
    }
    return false;
  }

  protected addLine(): void {
    this.lines.push(this.buildEmptyLine());
  }

  protected removeLine(index: number): void {
    this.lines.removeAt(index);
  }

  /** Prefills the catalogue price when a product/service is picked for a line (still editable after). */
  protected onSelectionChange(line: OrderLineForm, value: string): void {
    const item = this.findItem(value);
    if (item) {
      line.controls.price.setValue(item.price);
    }
  }

  /** Name of the selected product/service, for the compact select trigger. */
  protected selectionName(value: string): string {
    return this.findItem(value)?.name ?? '';
  }

  protected lineTotal(index: number): number {
    return this.lineAmount(this.lines.at(index));
  }

  /** Nudges a numeric control by `delta`, clamped to `min` (used by the +/- stepper buttons). */
  protected step(control: FormControl<number>, delta: number, min: number): void {
    const next = Math.max(min, Math.round(((control.value || 0) + delta) * 100) / 100);
    control.setValue(next);
    control.markAsDirty();
  }

  protected onSave(): void {
    if (this.form.invalid || this.lines.length === 0) {
      this.form.markAllAsTouched();
      return;
    }

    const raw = this.form.getRawValue();

    const products: ProductOrderRequestModel[] = [];
    const services: ServiceOrderRequestModel[] = [];
    for (const line of raw.lines) {
      const {kind, id} = this.parseSelection(line.selection);
      if (kind === 'product') {
        const product = this.findProductById(id);
        products.push({
          id,
          name: product?.name ?? '',
          price: line.price,
          status: product?.status ?? ProductStatus.Active,
          quantity: line.quantity,
          deliveryDate: line.deliveryDate,
        });
      } else if (kind === 'service') {
        const service = this.findServiceById(id);
        services.push({
          id,
          name: service?.name ?? '',
          price: line.price,
          status: service?.status ?? ServiceStatus.Active,
          // Merge the picked date with the picked time into one date-time.
          deliveryDate: this.combineDateTime(line.deliveryDate, line.serviceTime),
        });
      }
    }

    const request: UpdateOrderRequestModel = {
      customer: this.buildCustomer(raw.customerId),
      products,
      // Wire field is "solutions" (backend domain name).
      solutions: services,
      note: raw.note.trim() || undefined,
    };

    this.isSaving.set(true);
    this.ordersService
      .updateOrder(this.order.id, request)
      .pipe(finalize(() => this.isSaving.set(false)))
      .subscribe({
        next: () => {
          this.snackBar.open('Order updated.', 'Dismiss', { verticalPosition: 'top', duration: 3000 });
          this.dialogRef.close(true);
        },
        error: (error: HttpErrorResponse) => {
          console.error(error);
          this.snackBar.open('Could not update the order.', 'Dismiss', { verticalPosition: 'top', duration: 3000 });
        },
      });
  }

  /** Uses the selected existing customer's details for the update payload. */
  private buildCustomer(customerId: string): CustomerRequestModel {
    const existing =
      this.customers().find((customer) => customer.id === customerId) ?? this.order.customer;
    return {
      id: existing.id,
      name: existing.name,
      email: existing.email,
      phone: existing.phone,
      address: existing.address,
    };
  }

  /** A line's contribution to the total: price × quantity for products, price for services. */
  private lineAmount(line: OrderLineForm): number {
    const price = line.controls.price.value || 0;
    return this.lineKind(line) === 'service' ? price : price * (line.controls.quantity.value || 0);
  }

  /** Splits a "product:<id>" / "service:<id>" selection value into its kind and id. */
  private parseSelection(value: string): {kind: LineKind; id: string} {
    const [kind, id] = value.split(':');
    if (kind === 'product' || kind === 'service') {
      return {kind, id: id ?? ''};
    }
    return {kind: '', id: ''};
  }

  private findItem(value: string): ProductModel | ProductOrderModel | ServiceModel | ServiceOrderModel | undefined {
    const {kind, id} = this.parseSelection(value);
    if (kind === 'product') {
      return this.findProductById(id);
    }
    if (kind === 'service') {
      return this.findServiceById(id);
    }
    return undefined;
  }

  private buildEmptyLine(): OrderLineForm {
    return this.buildLine('', 0, 1, new Date(), new Date());
  }

  private buildProductLine(product: ProductOrderModel): OrderLineForm {
    return this.buildLine(
      `product:${product.id}`,
      product.priceAtOrderCreation,
      product.quantity,
      product.deliveryDate ? new Date(product.deliveryDate) : new Date(),
      new Date(),
    );
  }

  private buildServiceLine(service: ServiceOrderModel): OrderLineForm {
    // The stored delivery date-time seeds both the date field and the time field.
    const dateTime = service.deliveryDate ? new Date(service.deliveryDate) : new Date();
    return this.buildLine(`service:${service.id}`, service.priceAtOrderCreation, 1, dateTime, dateTime);
  }

  private buildLine(
    selection: string,
    price: number,
    quantity: number,
    deliveryDate: Date,
    serviceTime: Date,
  ): OrderLineForm {
    return new FormGroup({
      selection: new FormControl<string>(selection, {
        nonNullable: true,
        validators: Validators.required,
      }),
      price: new FormControl<number>(price, {
        nonNullable: true,
        validators: [Validators.required, Validators.min(0)],
      }),
      quantity: new FormControl<number>(quantity, {
        nonNullable: true,
        validators: [Validators.required, Validators.min(1)],
      }),
      deliveryDate: new FormControl(deliveryDate, {
        nonNullable: true,
        validators: Validators.required,
      }),
      serviceTime: new FormControl(serviceTime, {
        nonNullable: true,
        validators: Validators.required,
      }),
    });
  }

  /** Merges the date part of `date` with the time-of-day of `time` into a single Date. */
  private combineDateTime(date: Date, time: Date): Date {
    const merged = new Date(date);
    merged.setHours(time.getHours(), time.getMinutes(), 0, 0);
    return merged;
  }

  /** Finds a product by id in the catalogue, falling back to the order's own products. */
  private findProductById(id: string): ProductModel | ProductOrderModel | undefined {
    return (
      this.catalogue().find((product) => product.id === id) ??
      this.order.products.find((product) => product.id === id)
    );
  }

  /** Finds a service by id in the catalogue, falling back to the order's own services. */
  private findServiceById(id: string): ServiceModel | ServiceOrderModel | undefined {
    return (
      this.serviceCatalogue().find((service) => service.id === id) ??
      this.order.solutions.find((service) => service.id === id)
    );
  }
}

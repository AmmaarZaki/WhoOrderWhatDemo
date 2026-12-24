import {Component, computed, effect, inject, input, output, signal, untracked} from '@angular/core';
import {FormArray, FormControl, FormGroup, ReactiveFormsModule, Validators} from '@angular/forms';
import {takeUntilDestroyed, toSignal} from '@angular/core/rxjs-interop';
import {EMPTY, Subject, forkJoin} from 'rxjs';
import {catchError, finalize, startWith, switchMap} from 'rxjs/operators';
import {HttpErrorResponse} from '@angular/common/http';
import {AppCurrencyPipe} from '../../../shared/currency/app-currency.pipe';
import {MatCardModule} from '@angular/material/card';
import {MatFormFieldModule} from '@angular/material/form-field';
import {MatInputModule} from '@angular/material/input';
import {MatSelectModule} from '@angular/material/select';
import {MatButtonModule} from '@angular/material/button';
import {MatButtonToggleModule} from '@angular/material/button-toggle';
import {MatIconModule} from '@angular/material/icon';
import {MatDatepickerModule} from '@angular/material/datepicker';
import {MatTimepickerModule} from '@angular/material/timepicker';
import {DateAdapter, MAT_DATE_FORMATS} from '@angular/material/core';
import {MatProgressSpinnerModule} from '@angular/material/progress-spinner';
import {MatSnackBar} from '@angular/material/snack-bar';
import {DdMmYyyyDateAdapter, DD_MM_YYYY_FORMATS} from '../../../helpers/dd-mm-yyyy-date.adapter';
import {ProductsService} from '../../../products/services/products-service';
import {ServicesService} from '../../../services/services/services-service';
import {CustomersService} from '../../../customers/services/customers-service';
import {OrdersService} from '../../../orders/services/orders-service';
import {ProductModel} from '../../../products/models/product.model';
import {ProductStatus} from '../../../products/enums/product-status.enum';
import {ServiceModel} from '../../../services/models/service.model';
import {ServiceStatus} from '../../../services/enums/service-status.enum';
import {findSimilarCustomers} from '../../../customers/matching/similar-customers';
import {CustomerModel} from '../../../customers/models/customer.model';
import {ExtractedOrderModel} from '../../models/representations/extracted-order.model';
import {ExtractedProductModel} from '../../models/representations/extracted-product.model';
import {ExtractedServiceModel} from '../../models/representations/extracted-service.model';
import {CreateOrderRequestModel} from '../../../orders/models/requests/create-order-request.model';
import {CustomerRequestModel} from '../../../customers/models/requests/customer-request.model';
import {ProductOrderRequestModel} from '../../../products/models/requests/product-order-request.model';
import {ServiceOrderRequestModel} from '../../../services/models/requests/service-order-request.model';
import {errorDetail} from '../../../shared/http/error-detail';
import {phoneValidator} from '../../../shared/validators/phone.validator';

/** Empty Guid sentinel: tells the backend to create a new entity instead of reusing one by id. */
const NEW_ENTITY_ID = '00000000-0000-0000-0000-000000000000';

/** Stands in for an id while a line's item has yet to be added to the catalogue. */
const NEW_ITEM = 'new';

/** The least a new item may cost, so nobody saves one without setting a price. */
const MIN_NEW_PRICE = 0.01;

type EntityMode = 'existing' | 'new';

/** What a line's dropdown is pointing at. Empty until the user picks something. */
type LineKind = 'product' | 'service' | '';

/**
 * A single order line. `selection` encodes both the kind and the id as
 * "product:<id>" / "service:<id>" so products and services can share one dropdown.
 * An unmatched item being added to the catalogue uses "new" as its id.
 * `quantity` only applies to products (hidden and ignored for services).
 */
type OrderLineForm = FormGroup<{
  /** What the customer asked for, when the catalogue has no such item. Empty otherwise. */
  unmatchedName: FormControl<string>;
  selection: FormControl<string>;
  price: FormControl<number>;
  quantity: FormControl<number>;
  deliveryDate: FormControl<Date>;
  // Time-of-day for service lines (the date comes from deliveryDate). Ignored for products.
  serviceTime: FormControl<Date>;
}>;

@Component({
  selector: 'app-create-order',
  host: {'[class.embedded]': 'embedded()'},
  imports: [
    ReactiveFormsModule,
    AppCurrencyPipe,
    MatCardModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    MatButtonModule,
    MatButtonToggleModule,
    MatIconModule,
    MatDatepickerModule,
    MatTimepickerModule,
    MatProgressSpinnerModule,
  ],
  providers: [
    {provide: DateAdapter, useClass: DdMmYyyyDateAdapter},
    {provide: MAT_DATE_FORMATS, useValue: DD_MM_YYYY_FORMATS},
  ],
  templateUrl: './create-order.html',
  styleUrl: './create-order.scss',
})
export class CreateOrder {
  /** Order pre-extracted from a DM; used to pre-fill the customer and the order lines. */
  readonly extracted = input<ExtractedOrderModel | null>(null);

  /**
   * Set when hosted inside a dialog: the dialog supplies the title, so the card header is
   * dropped, and the action row is pinned like every other dialog's footer.
   */
  readonly embedded = input(false);

  /** Emitted after an order is successfully created (lets a dialog wrapper close itself). */
  readonly created = output<void>();

  private readonly productsService = inject(ProductsService);
  private readonly servicesService = inject(ServicesService);
  private readonly customersService = inject(CustomersService);
  private readonly ordersService = inject(OrdersService);
  private readonly snackBar = inject(MatSnackBar);

  protected readonly isSaving = signal(false);

  /** Existing customers the extracted name might refer to. Empty once the user has decided. */
  protected readonly similarCustomers = signal<CustomerModel[]>([]);

  /** Emits to load the lists again, e.g. after an order added something to them. */
  private readonly reload = new Subject<void>();

  /** Undefined until all three lists have arrived. */
  private readonly lists = toSignal(
    this.reload.pipe(
      startWith(undefined),
      switchMap(() =>
        forkJoin({
          products: this.productsService.getProducts(),
          services: this.servicesService.getServices(),
          customers: this.customersService.getCustomers(),
        }).pipe(
          catchError((error: unknown) => {
            console.error(error);
            this.snackBar.open('Could not load your catalogue. Please refresh the page.', 'Dismiss', {verticalPosition: 'top'});
            return EMPTY;
          }),
        ),
      ),
    ),
  );
  private readonly listsLoaded = computed(() => this.lists() !== undefined);

  protected readonly products = computed<ProductModel[]>(() => this.lists()?.products ?? []);
  protected readonly services = computed<ServiceModel[]>(() => this.lists()?.services ?? []);
  protected readonly customers = computed<CustomerModel[]>(() => this.lists()?.customers ?? []);

  readonly form = new FormGroup({
    customerMode: new FormControl<EntityMode>('existing', {nonNullable: true}),
    customerId: new FormControl<string>('', {nonNullable: true, validators: Validators.required}),
    newCustomer: new FormGroup({
      name: new FormControl<string>('', {nonNullable: true, validators: Validators.required}),
      email: new FormControl<string>('', {nonNullable: true, validators: Validators.email}),
      phone: new FormControl<string>('', {nonNullable: true, validators: phoneValidator}),
      address: new FormControl<string>('', {nonNullable: true}),
    }),
    notes: new FormControl<string>('', {nonNullable: true}),
    lines: new FormArray<OrderLineForm>([]),
  });

  /** Live snapshot of the form so the template stays reactive (this app is zoneless). */
  private readonly formValue = toSignal(this.form.valueChanges, {
    initialValue: this.form.getRawValue(),
  });

  /** Selected customer mode; recomputed on every form change so the template @if reacts. */
  protected readonly customerMode = computed<EntityMode>(() => {
    this.formValue();
    return this.form.controls.customerMode.value;
  });

  protected readonly orderTotal = computed(() => {
    this.formValue();
    return this.lines.controls.reduce((sum, line) => sum + this.lineAmount(line), 0);
  });

  constructor() {
    // Enable/disable customer controls to match the selected mode (disabled controls skip validation).
    this.form.controls.customerMode.valueChanges
      .pipe(startWith(this.form.controls.customerMode.value), takeUntilDestroyed())
      .subscribe((mode) => this.applyCustomerMode(mode));

    // Whenever a new extracted order arrives, pre-fill the customer and rebuild the order lines.
    // Waits for the lists, or everything would look like it is missing from the catalogue.
    // untracked: react to the extraction only, not to later catalogue signal updates.
    effect(() => {
      const order = this.extracted();
      if (!order || !this.listsLoaded()) {
        return;
      }
      untracked(() => this.applyExtractedOrder(order));
    });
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

  /** Prefills the catalogue price when a product/service is picked for a line (still editable after). */
  protected onSelectionChange(line: OrderLineForm, value: string): void {
    const {price} = line.controls;
    price.setValidators([Validators.required, Validators.min(this.isNew(value) ? MIN_NEW_PRICE : 0)]);
    price.setValue(this.findItem(value)?.price ?? 0);
  }

  /** True while the customer asked for something the catalogue lacks and nothing is picked for it. */
  protected needsMatching(line: OrderLineForm): boolean {
    return line.controls.unmatchedName.value !== '' && line.controls.selection.value === '';
  }

  /** True when saving the order will add this line's item to the catalogue. */
  protected isNew(value: string): boolean {
    return this.parseSelection(value).id === NEW_ITEM;
  }

  protected addAsNew(line: OrderLineForm, kind: 'product' | 'service'): void {
    const value = `${kind}:${NEW_ITEM}`;
    line.controls.selection.setValue(value);
    this.onSelectionChange(line, value);
    line.controls.price.markAsTouched();
  }

  /** Name of the selected product/service, for the compact select trigger. */
  protected selectionName(line: OrderLineForm): string {
    const value = line.controls.selection.value;
    return this.isNew(value) ? `${line.controls.unmatchedName.value} (new)` : (this.findItem(value)?.name ?? '');
  }

  protected lineTotal(index: number): number {
    return this.lineAmount(this.lines.at(index));
  }

  protected addLine(): void {
    this.lines.push(this.buildLine());
  }

  /** Nudges a numeric control by `delta`, clamped to `min` (used by the +/- stepper buttons). */
  protected step(control: FormControl<number>, delta: number, min: number): void {
    const next = Math.max(min, Math.round(((control.value || 0) + delta) * 100) / 100);
    control.setValue(next);
    control.markAsDirty();
  }

  protected removeLine(index: number): void {
    this.lines.removeAt(index);
  }

  protected onSubmit(): void {
    if (this.form.invalid || this.lines.length === 0) {
      this.form.markAllAsTouched();
      return;
    }

    const raw = this.form.getRawValue();

    let customer: CustomerRequestModel;
    if (raw.customerMode === 'new') {
      customer = {
        id: NEW_ENTITY_ID,
        name: raw.newCustomer.name.trim(),
        email: raw.newCustomer.email.trim() || undefined,
        phone: raw.newCustomer.phone.trim() || undefined,
        address: raw.newCustomer.address.trim() || undefined,
      };
    } else {
      const existing = this.customers().find((c) => c.id === raw.customerId)!;
      customer = {
        id: existing.id,
        name: existing.name,
        email: existing.email,
        phone: existing.phone,
        address: existing.address,
      };
    }

    const products: ProductOrderRequestModel[] = [];
    const services: ServiceOrderRequestModel[] = [];
    for (const line of raw.lines) {
      const {kind, id} = this.parseSelection(line.selection);
      const wireId = id === NEW_ITEM ? NEW_ENTITY_ID : id;
      if (kind === 'product') {
        const product = this.findProductById(id);
        products.push({
          id: wireId,
          name: product?.name ?? line.unmatchedName,
          price: line.price,
          status: product?.status ?? ProductStatus.Active,
          quantity: line.quantity,
          deliveryDate: line.deliveryDate,
        });
      } else if (kind === 'service') {
        const service = this.findServiceById(id);
        services.push({
          id: wireId,
          name: service?.name ?? line.unmatchedName,
          price: line.price,
          status: service?.status ?? ServiceStatus.Active,
          // Merge the picked date with the picked time into one date-time.
          deliveryDate: this.combineDateTime(line.deliveryDate, line.serviceTime),
        });
      }
    }

    const request: CreateOrderRequestModel = {
      customer,
      note: raw.notes.trim() || undefined,
      products,
      // Wire field is "solutions" (backend domain name).
      solutions: services,
    };

    this.isSaving.set(true);
    this.ordersService
      .createOrder(request)
      .pipe(finalize(() => this.isSaving.set(false)))
      .subscribe({
        next: () => {
          this.snackBar.open('Order created.', 'Dismiss', { verticalPosition: 'top', duration: 3000 });
          this.resetForm();
          // The order may have added a customer, product or service that the next one refers to.
          this.reload.next();
          this.created.emit();
        },
        error: (error: HttpErrorResponse) => {
          console.error(error);
          this.snackBar.open(errorDetail(error, 'Could not create the order.'), 'Dismiss', {verticalPosition: 'top', duration: 5000});
        },
      });
  }

  protected useCustomer(customer: CustomerModel): void {
    this.form.controls.customerMode.setValue('existing');
    this.form.controls.customerId.setValue(customer.id);
    this.similarCustomers.set([]);
  }

  protected keepAsNewCustomer(): void {
    this.similarCustomers.set([]);
  }

  private resetForm(): void {
    this.similarCustomers.set([]);
    this.lines.clear();
    this.form.reset();
    this.applyCustomerMode(this.form.controls.customerMode.value);
  }

  private applyCustomerMode(mode: EntityMode): void {
    const {customerId, newCustomer} = this.form.controls;
    if (mode === 'new') {
      customerId.disable({emitEvent: false});
      newCustomer.enable({emitEvent: false});
    } else {
      customerId.enable({emitEvent: false});
      newCustomer.disable({emitEvent: false});
    }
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

  private findItem(value: string): ProductModel | ServiceModel | undefined {
    const {kind, id} = this.parseSelection(value);
    if (kind === 'product') {
      return this.findProductById(id);
    }
    if (kind === 'service') {
      return this.findServiceById(id);
    }
    return undefined;
  }

  /**
   * Pre-fills the whole form (customer + lines) from an AI-extracted order. Starts from an empty
   * form, so nothing from the previous DM (a customer, an allergy note) ends up on this order.
   */
  private applyExtractedOrder(order: ExtractedOrderModel): void {
    this.resetForm();
    this.prefillCustomer(order.customerName);
    this.prefillNote(order.note);

    for (const item of order.products) {
      this.lines.push(this.buildLine(item));
    }
    for (const item of order.solutions) {
      this.lines.push(this.buildServiceLine(item));
    }
  }

  /** Selects the matching existing customer, or switches to "new" mode pre-filled with the name. */
  private prefillCustomer(name: string | null): void {
    const trimmed = (name ?? '').trim();
    if (!trimmed) {
      return;
    }
    const needle = trimmed.toLowerCase();
    const match = this.customers().find((customer) => customer.name.toLowerCase() === needle);
    if (match) {
      this.form.controls.customerMode.setValue('existing');
      this.form.controls.customerId.setValue(match.id);
    } else {
      this.form.controls.customerMode.setValue('new');
      this.form.controls.newCustomer.controls.name.setValue(trimmed);
      this.similarCustomers.set(findSimilarCustomers(trimmed, this.customers()));
    }
  }

  private prefillNote(note: string | null): void {
    const trimmed = (note ?? '').trim();
    if (!trimmed) {
      return;
    }
    this.form.controls.notes.setValue(trimmed);
  }

  /** Builds a single order line, optionally pre-filled from an extracted product. */
  private buildLine(item?: ExtractedProductModel): OrderLineForm {
    // Map the extracted product name to a catalogue product where possible.
    const matched = item ? this.findProductByName(item.productName) : undefined;

    return new FormGroup({
      unmatchedName: new FormControl(item && !matched ? item.productName.trim() : '', {nonNullable: true}),
      selection: new FormControl<string>(matched ? `product:${matched.id}` : '', {
        nonNullable: true,
        validators: Validators.required,
      }),
      price: new FormControl<number>(matched?.price ?? 0, {
        nonNullable: true,
        validators: [Validators.required, Validators.min(0)],
      }),
      quantity: new FormControl<number>(item?.quantity ?? 1, {
        nonNullable: true,
        validators: [Validators.required, Validators.min(1)],
      }),
      deliveryDate: new FormControl(item?.deliveryDate ? new Date(item.deliveryDate) : new Date(), {
        nonNullable: true,
        validators: Validators.required,
      }),
      serviceTime: new FormControl(item?.deliveryDate ? new Date(item.deliveryDate) : new Date(), {
        nonNullable: true,
        validators: Validators.required,
      }),
    });
  }

  /** Builds an order line for an extracted service, matched to the catalogue by name where possible. */
  private buildServiceLine(item: ExtractedServiceModel): OrderLineForm {
    const matched = this.findServiceByName(item.solutionName);
    const date = item.deliveryDate ? new Date(item.deliveryDate) : new Date();

    return new FormGroup({
      unmatchedName: new FormControl(matched ? '' : item.solutionName.trim(), {nonNullable: true}),
      selection: new FormControl<string>(matched ? `service:${matched.id}` : '', {
        nonNullable: true,
        validators: Validators.required,
      }),
      price: new FormControl<number>(matched?.price ?? 0, {
        nonNullable: true,
        validators: [Validators.required, Validators.min(0)],
      }),
      quantity: new FormControl<number>(1, {
        nonNullable: true,
        validators: [Validators.required, Validators.min(1)],
      }),
      deliveryDate: new FormControl(date, {
        nonNullable: true,
        validators: Validators.required,
      }),
      serviceTime: new FormControl(date, {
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

  /** Exact (case-insensitive) catalogue match; used to map extracted product names to catalogue ids. */
  private findProductByName(name: string): ProductModel | undefined {
    const needle = name.trim().toLowerCase();
    if (!needle) {
      return undefined;
    }
    return this.products().find((product) => product.name.toLowerCase() === needle);
  }

  private findProductById(id: string): ProductModel | undefined {
    return this.products().find((product) => product.id === id);
  }

  private findServiceById(id: string): ServiceModel | undefined {
    return this.services().find((service) => service.id === id);
  }

  /** Exact (case-insensitive) catalogue match; used to map extracted service names to catalogue ids. */
  private findServiceByName(name: string): ServiceModel | undefined {
    const needle = name.trim().toLowerCase();
    if (!needle) {
      return undefined;
    }
    return this.services().find((service) => service.name.toLowerCase() === needle);
  }
}

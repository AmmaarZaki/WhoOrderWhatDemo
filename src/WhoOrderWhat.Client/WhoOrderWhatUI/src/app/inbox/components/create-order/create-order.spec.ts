import {ComponentFixture, TestBed} from '@angular/core/testing';
import {provideHttpClient} from '@angular/common/http';
import {provideHttpClientTesting} from '@angular/common/http/testing';
import {Observable, Subject, of} from 'rxjs';
import {beforeEach, describe, expect, it, vi} from 'vitest';

import {CreateOrder} from './create-order';
import {ProductsService} from '../../../products/services/products-service';
import {ServicesService} from '../../../services/services/services-service';
import {CustomersService} from '../../../customers/services/customers-service';
import {ProductStatus} from '../../../products/enums/product-status.enum';
import {OrdersService} from '../../../orders/services/orders-service';
import {ExtractedOrderModel} from '../../models/representations/extracted-order.model';

const BAGEL = {
  id: 'p1',
  name: 'Bagel',
  price: 2.34,
  status: ProductStatus.Active,
};

const CROISSANT = {
  id: 'p2',
  name: 'Croissant',
  price: 1.5,
  status: ProductStatus.Active,
};

function extractedOrder(quantity: number): ExtractedOrderModel {
  return {
    customerName: 'ammaar',
    products: [{productName: 'Bagel', quantity, deliveryDate: '2026-07-26'}],
    solutions: [],
    note: 'no nuts im allergic; if im not home put it in the box in my porch',
  };
}

describe('CreateOrder', () => {
  const createOrder = vi.fn(() => of(undefined));
  const getProducts = vi.fn((): Observable<unknown[]> => of([BAGEL, CROISSANT]));
  let fixture: ComponentFixture<CreateOrder>;

  /** Value shown in the rendered quantity box (what the user actually sees). */
  function renderedQuantity(): string {
    const input: HTMLInputElement = fixture.nativeElement.querySelector(
      '.line-qty input[type="number"]',
    );
    return input.value;
  }

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [CreateOrder],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        {provide: OrdersService, useValue: {createOrder}},
        {provide: ProductsService, useValue: {getProducts}},
        {provide: ServicesService, useValue: {getServices: () => of([])}},
        {provide: CustomersService, useValue: {getCustomers: () => of([{id: 'c1', name: 'Sarah Tan'}])}},
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(CreateOrder);
    await fixture.whenStable();
  });

  it('prefills the quantity from the extracted order', async () => {
    fixture.componentRef.setInput('extracted', extractedOrder(3));
    await fixture.whenStable();

    expect(renderedQuantity()).toBe('3');
  });

  // Re-extracting rebuilds the line FormGroups. The rendered inputs must follow the new
  // controls, otherwise the box keeps showing the previous extraction's quantity while the
  // order total is computed from the new one.
  it('updates the rendered quantity when a second extraction changes it', async () => {
    fixture.componentRef.setInput('extracted', extractedOrder(3));
    await fixture.whenStable();

    fixture.componentRef.setInput('extracted', extractedOrder(5));
    await fixture.whenStable();

    expect(renderedQuantity()).toBe('5');
  });

  // Removing a row shifts the survivors down, so an index-tracked view would leave the
  // remaining inputs bound to the removed row's controls.
  it('shows the surviving row after an earlier row is removed', async () => {
    fixture.componentRef.setInput('extracted', {
      customerName: 'ammaar',
      products: [
        {productName: 'Bagel', quantity: 3, deliveryDate: '2026-07-26'},
        {productName: 'Croissant', quantity: 7, deliveryDate: '2026-07-26'},
      ],
      solutions: [],
      note: null,
    } satisfies ExtractedOrderModel);
    await fixture.whenStable();

    (fixture.componentInstance as never as {removeLine: (i: number) => void}).removeLine(0);
    await fixture.whenStable();

    expect(renderedQuantity()).toBe('7');
  });

  it('keeps the rendered quantity and the order total in agreement', async () => {
    fixture.componentRef.setInput('extracted', extractedOrder(3));
    await fixture.whenStable();

    fixture.componentRef.setInput('extracted', extractedOrder(5));
    await fixture.whenStable();

    const total: number = (fixture.componentInstance as never as {orderTotal: () => number})
      .orderTotal();
    expect(total).toBeCloseTo(11.7, 2);
    expect(Number(renderedQuantity()) * BAGEL.price).toBeCloseTo(total, 2);
  });

  describe('with something the catalogue lacks', () => {
    const submit = () => fixture.nativeElement.querySelector('button[type="submit"]') as HTMLButtonElement;
    const text = () => fixture.nativeElement.textContent as string;

    beforeEach(async () => {
      createOrder.mockClear();
      fixture.componentRef.setInput('extracted', {
        customerName: 'Priya',
        products: [{productName: 'lavender soaps', quantity: 4, deliveryDate: null}],
        solutions: [],
        note: null,
      } satisfies ExtractedOrderModel);
      await fixture.whenStable();
    });

    it('names the item and blocks saving until it is dealt with', () => {
      expect(text()).toContain('lavender soaps');
      expect(text()).toContain("isn't in your catalogue");
      expect(submit().disabled).toBe(true);
    });

    it('adds it as a new product once it has a price', async () => {
      const buttons: HTMLButtonElement[] = [...fixture.nativeElement.querySelectorAll('.unmatched button')];
      buttons.find((button) => button.textContent?.includes('product'))!.click();
      await fixture.whenStable();
      expect(submit().disabled).toBe(true);

      fixture.componentInstance.form.controls.lines.at(0).controls.price.setValue(6.5);
      await fixture.whenStable();
      expect(submit().disabled).toBe(false);
      submit().click();

      expect(createOrder).toHaveBeenCalledWith(
        expect.objectContaining({
          products: [
            expect.objectContaining({
              id: '00000000-0000-0000-0000-000000000000',
              name: 'lavender soaps',
              price: 6.5,
              quantity: 4,
            }),
          ],
        }),
      );
    });
  });

  describe('with a name close to an existing customer', () => {
    const form = () => fixture.componentInstance.form.controls;

    async function click(label: string): Promise<void> {
      const buttons: HTMLButtonElement[] = [...fixture.nativeElement.querySelectorAll('.unmatched button')];
      buttons.find((button) => button.textContent?.includes(label))!.click();
      await fixture.whenStable();
    }

    beforeEach(async () => {
      fixture.componentRef.setInput('extracted', {...extractedOrder(1), customerName: 'Sara Tan'});
      await fixture.whenStable();
    });

    it('switches to the existing customer when accepted', async () => {
      await click('Sarah Tan');

      expect(form().customerMode.value).toBe('existing');
      expect(form().customerId.value).toBe('c1');
      expect(fixture.nativeElement.querySelector('.unmatched')).toBeNull();
    });

    it('keeps the new customer when declined', async () => {
      await click('add as new');

      expect(form().customerMode.value).toBe('new');
      expect(form().newCustomer.controls.name.value).toBe('Sara Tan');
      expect(fixture.nativeElement.querySelector('.unmatched')).toBeNull();
    });
  });

  it('carries nothing over from the previous DM', async () => {
    const form = fixture.componentInstance.form.controls;
    const nothingFound: ExtractedOrderModel = {customerName: null, products: [], solutions: [], note: null};

    fixture.componentRef.setInput('extracted', {...extractedOrder(3), customerName: 'Sarah Tan'});
    await fixture.whenStable();
    expect(form.customerId.value).toBe('c1');
    fixture.componentRef.setInput('extracted', {...nothingFound});
    await fixture.whenStable();

    expect(form.customerId.value).toBe('');
    expect(form.notes.value).toBe('');
    expect(form.lines.length).toBe(0);

    fixture.componentRef.setInput('extracted', {...nothingFound, customerName: 'Priya'});
    await fixture.whenStable();
    form.newCustomer.controls.email.setValue('priya@mail.example');
    fixture.componentRef.setInput('extracted', {...nothingFound, customerName: 'Leo'});
    await fixture.whenStable();

    expect(form.newCustomer.getRawValue()).toEqual({name: 'Leo', email: '', phone: '', address: ''});
  });

  it('recognises an item that the previous order added', async () => {
    const soap = {id: 'p3', name: 'lavender soaps', price: 6.5, status: ProductStatus.Active};
    const order = {
      customerName: 'Sarah Tan',
      products: [{productName: 'lavender soaps', quantity: 1, deliveryDate: null}],
      solutions: [],
      note: null,
    };
    const lines = fixture.componentInstance.form.controls.lines;
    fixture.componentRef.setInput('extracted', {...order});
    await fixture.whenStable();
    lines.at(0).patchValue({selection: 'product:new', price: 6.5});
    await fixture.whenStable();

    getProducts.mockReturnValueOnce(of([BAGEL, CROISSANT, soap]));
    fixture.nativeElement.querySelector('button[type="submit"]').click();
    fixture.componentRef.setInput('extracted', {...order});
    await fixture.whenStable();

    expect(lines.at(0).controls.selection.value).toBe('product:p3');
  });

  it('waits for the catalogue before matching', async () => {
    const products = new Subject<unknown[]>();
    getProducts.mockReturnValueOnce(products);
    fixture = TestBed.createComponent(CreateOrder);
    fixture.componentRef.setInput('extracted', extractedOrder(3));
    await fixture.whenStable();
    expect(fixture.componentInstance.form.controls.lines.length).toBe(0);

    products.next([BAGEL]);
    products.complete();
    await fixture.whenStable();

    expect(fixture.componentInstance.form.controls.lines.at(0).controls.selection.value).toBe('product:p1');
  });
});

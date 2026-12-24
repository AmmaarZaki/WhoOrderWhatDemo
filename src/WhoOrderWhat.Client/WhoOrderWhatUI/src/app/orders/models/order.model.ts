import { CustomerModel } from '../../customers/models/customer.model';
import { ProductOrderModel } from '../../products/models/product.model';
import { ServiceOrderModel } from '../../services/models/service.model';
import {OrderStatus} from '../enums/order-status.enum';

export interface OrderModel {
  id: string;
  number: number;
  customer: CustomerModel;
  products: ProductOrderModel[];
  // Wire field is "solutions" (backend domain name); presented as "services" in the UI.
  solutions: ServiceOrderModel[];
  totalPrice: number;
  orderDate: string;
  note?: string;
  status: OrderStatus;
}

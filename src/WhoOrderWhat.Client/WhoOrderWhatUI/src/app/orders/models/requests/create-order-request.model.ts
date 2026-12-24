import {CustomerRequestModel} from '../../../customers/models/requests/customer-request.model';
import {ProductOrderRequestModel} from '../../../products/models/requests/product-order-request.model';
import {ServiceOrderRequestModel} from '../../../services/models/requests/service-order-request.model';

export interface CreateOrderRequestModel {
  customer: CustomerRequestModel;
  products: ProductOrderRequestModel[];
  // Wire field is "solutions" (backend domain name); presented as "services" in the UI.
  solutions: ServiceOrderRequestModel[];
  note?: string;
}

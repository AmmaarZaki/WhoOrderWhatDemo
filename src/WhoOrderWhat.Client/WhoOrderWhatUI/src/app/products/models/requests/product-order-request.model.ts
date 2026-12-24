import {ProductRequestModel} from './product-request.model';

export interface ProductOrderRequestModel extends ProductRequestModel {
  quantity: number;
  deliveryDate: Date;
}

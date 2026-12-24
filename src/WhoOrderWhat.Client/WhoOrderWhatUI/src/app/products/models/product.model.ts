import {ProductStatus} from '../enums/product-status.enum';

export interface ProductModel {
  id: string;
  name: string;
  price: number;
  status: ProductStatus;
}

export interface ProductOrderModel extends ProductModel {
  quantity: number;
  priceAtOrderCreation: number;
  deliveryDate: string;
}

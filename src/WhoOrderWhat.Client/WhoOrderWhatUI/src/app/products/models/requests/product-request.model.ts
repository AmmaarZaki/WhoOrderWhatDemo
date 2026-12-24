import {ProductStatus} from '../../enums/product-status.enum';

export interface ProductRequestModel {
  id: string;
  name: string;
  price: number;
  status: ProductStatus;
}

import { ExtractedProductModel } from './extracted-product.model';
import { ExtractedServiceModel } from './extracted-service.model';

export interface ExtractedOrderModel {
  customerName: string | null;
  products: ExtractedProductModel[];
  solutions: ExtractedServiceModel[];
  note: string | null;
}

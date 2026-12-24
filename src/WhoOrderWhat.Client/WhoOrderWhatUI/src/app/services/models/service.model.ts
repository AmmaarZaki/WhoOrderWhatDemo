import {ServiceStatus} from '../enums/service-status.enum';

export interface ServiceModel {
  id: string;
  name: string;
  price: number;
  status: ServiceStatus;
}

export interface ServiceOrderModel extends ServiceModel {
  priceAtOrderCreation: number;
  deliveryDate: string;
}

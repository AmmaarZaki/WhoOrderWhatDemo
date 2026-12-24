import {ServiceStatus} from '../../enums/service-status.enum';

export interface ServiceOrderRequestModel {
  id: string;
  name: string;
  price: number;
  status: ServiceStatus;
  deliveryDate: Date;
}

import {ServiceStatus} from '../../enums/service-status.enum';

export interface ServiceRequestModel {
  name: string;
  price: number;
  status: ServiceStatus;
}

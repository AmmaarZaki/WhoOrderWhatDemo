import {CreateOrderRequestModel} from './create-order-request.model';

/** The server works out the total, and the status has its own endpoint. */
export type UpdateOrderRequestModel = CreateOrderRequestModel;

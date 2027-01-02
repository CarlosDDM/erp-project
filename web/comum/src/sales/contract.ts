import type { Endpoint, Page } from '../core/contract';

export type PaymentMethod = 'Cash' | 'Pix' | 'DebitCard' | 'CreditCard';
export type OrderStatus = 'Approved' | 'Pending' | 'Canceled';
export type DevolutionStatus = 'Pending' | 'Approved' | 'Canceled';

export interface OrderSummary {
  id: number;
  companyName: string;
  userName: string;
  amount: number;
  status: OrderStatus;
  createdAt: string;
  paidAt: null | string;
  paymentMethods: PaymentMethod[];
  hasDevolution: boolean;
  channelName: null | string;
}

export interface OrderItem {
  id: number;
  productName: string;
  packagingName: null | string;
  packageUnits: number;
  quantity: number;
  unitPrice: number;
  discount: number;
  total: number;
}

export interface Order {
  id: number;
  companyId: number;
  companyName: string;
  userName: string;
  amount: number;
  status: OrderStatus;
  createdAt: string;
  paidAt: null | string;
  cancelReason: null | string;
  change: number;
  channelName: null | string;
  items: OrderItem[];
  payments: { id: number; method: PaymentMethod; receivedAmount: number }[];
}

export interface ReturnSummary {
  id: number;
  orderId: number;
  companyName: string;
  reason: null | string;
  refundTotal: number;
  createdAt: string;
}

export interface Return {
  id: number;
  orderId: number;
  companyName: string;
  userName: string;
  reason: null | string;
  createdAt: string;
  channelName: null | string;
  items: {
    id: number;
    orderItemId: number;
    productName: string;
    packagingName: null | string;
    packageUnits: number;
    quantity: number;
    returnToStock: boolean;
    refundAmount: number;
    status: DevolutionStatus;
  }[];
}

/** O caixa, no que a conferência do fechamento mostra. */
export interface CashClosing {
  countsOnClose: boolean;
  openingKnown: boolean;
  totalDifference: null | number;
  closings: {
    method: PaymentMethod;
    expected: null | number;
    counted: null | number;
    difference: null | number;
  }[];
}

export interface OrderFilters {
  CompanyId?: number;
  Status?: OrderStatus;
  PaymentMethod?: PaymentMethod;
  From?: string;
  To?: string;
  Page?: number;
  PageSize?: number;
}

export interface ReturnFilters {
  OrderId?: number;
  CompanyId?: number;
  From?: string;
  To?: string;
  Page?: number;
  PageSize?: number;
}

export interface NewReturn {
  orderId: number;
  companyId: number;
  userId: number;
  reason: null | string;
  items: { orderItemId: number; quantity: number; returnToStock: boolean }[];
}

/** Consulta e cancelamento de vendas, e as devoluções delas. */
export interface SalesContract {
  '/api/Order': {
    get: Endpoint<Page<OrderSummary> & { paidAmount: number }, never, OrderFilters>;
  };
  '/api/Order/{id}': { get: Endpoint<Order, never, never, { id: number }> };
  '/api/Order/{id}/cancel': {
    post: Endpoint<Order, { userId: number; reason: string }, never, { id: number }>;
  };
  '/api/Devolution': {
    get: Endpoint<Page<ReturnSummary>, never, ReturnFilters>;
    post: Endpoint<Return, NewReturn>;
  };
  '/api/Devolution/{id}': { get: Endpoint<Return, never, never, { id: number }> };
  '/api/Devolution/{id}/approve': {
    patch: Endpoint<
      Return,
      { userId: number; refundMethod: PaymentMethod | null },
      never,
      { id: number }
    >;
  };
  '/api/Devolution/{id}/cancel': {
    patch: Endpoint<Return, Record<string, never>, never, { id: number }>;
  };
}

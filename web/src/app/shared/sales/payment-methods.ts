import type { Schema } from '../../core/api/api';

export type PaymentMethod = Schema['OrderPaymentMethod'];
export const PAYMENT_METHODS: PaymentMethod[] = ['Cash', 'Pix', 'DebitCard', 'CreditCard'];

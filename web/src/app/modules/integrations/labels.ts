import type { Schema } from '../../core/api/api';

type Status = Schema['InboundOrderStatus'];
type Tone = 'bad' | 'info' | 'good' | 'neutral';

export const STATUSES: Record<Status, { label: string; tone: Tone }> = {
  Received: { label: 'Na fila', tone: 'info' },
  AwaitingPayment: { label: 'Aguardando pagamento', tone: 'neutral' },
  AwaitingApproval: { label: 'Aguardando aprovação', tone: 'info' },
  Failed: { label: 'Com erro', tone: 'bad' },
  Completed: { label: 'Virou venda', tone: 'good' },
  Canceled: { label: 'Cancelado', tone: 'neutral' },
  Rejected: { label: 'Recusado', tone: 'neutral' },
};

export const CHANNEL_TYPES: Record<Schema['ChannelType'], string> = {
  Ecommerce: 'Loja virtual',
  SalesForce: 'Força de vendas',
};

export const ATTEMPTS: Record<Schema['InboundAttemptResult'], string> = {
  Sold: 'Virou venda',
  Canceled: 'Cancelado',
  Waiting: 'Esperando',
  Failed: 'Não deu certo',
  Retry: 'Vai tentar de novo',
  Ignored: 'Aviso ignorado',
  Approved: 'Aprovado',
  Rejected: 'Recusado',
  Reprocess: 'Novo processamento',
  Reviewed: 'Conferido',
};

/** O selo de um pedido: o que precisa de conferência aparece antes da situação. */
export function badgeOf(order: { status: Status; needsReview: boolean }): {
  label: string;
  tone: Tone;
} {
  return order.needsReview ? { label: 'Conferir', tone: 'bad' } : STATUSES[order.status];
}

/** O número que a pessoa vê no canal, quando difere do identificador. */
export const numberOf = (order: { externalNumber: string; reference?: string | null }): string =>
  order.reference ?? order.externalNumber;

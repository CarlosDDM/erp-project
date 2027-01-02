import type { Schema } from '../../../core/api/api';
import type { ModuleId } from '@erp/comum/core/modules';

type Issue = Schema['InboundIssueResponse'];

export interface Shortcut {
  label: string;
  module: ModuleId;
  link: string[];
  query?: Record<string, string | number>;
}

/** As telas que corrigem cada erro; só aparecem para quem pode abri-las. */
export function shortcuts(
  issue: Issue,
  context: { channelId: number; saleId: number | null; productName?: string | null },
): Shortcut[] {
  const product = issue.productId
    ? {
        label: 'Abrir produto',
        module: 'catalog' as const,
        link: ['/catalogo/produtos', String(issue.productId)],
      }
    : undefined;
  const channel: Shortcut = {
    label: 'Abrir canal',
    module: 'integrations',
    link: ['/integracoes/canais'],
    query: { canal: context.channelId },
  };
  const sale: Shortcut[] = context.saleId
    ? [
        {
          label: 'Ver venda',
          module: 'sales',
          link: ['/vendas'],
          query: { venda: context.saleId },
        },
      ]
    : [];

  switch (issue.code) {
    case 'ProductNotFound':
      return [
        { label: 'Cadastrar produto', module: 'catalog', link: ['/catalogo/produtos/novo'] },
        { label: 'Procurar produto', module: 'catalog', link: ['/catalogo/produtos'] },
      ];
    case 'ProductWithoutPrice':
    case 'PriceMismatch':
    case 'PriceDifference':
      return [
        {
          label: 'Ver preço',
          module: 'management',
          link: ['/gestao/precos'],
          query: context.productName ? { busca: context.productName } : undefined,
        },
      ];
    case 'InsufficientStock':
      return [
        { label: 'Ajustar estoque', module: 'stock', link: ['/estoque'] },
        { label: 'Lançar entrada', module: 'stock', link: ['/estoque/entradas/nova'] },
      ];
    case 'SaleBlocked':
    case 'InvalidQuantity':
    case 'QuantityNotMultiple':
      return product ? [product] : [];
    case 'PaymentNotMapped':
    case 'ChannelDisabled':
    case 'UserUnavailable':
      return [channel];
    case 'StoreUnavailable':
      return [
        { label: 'Abrir lojas', module: 'settings', link: ['/configuracoes/lojas'] },
        channel,
      ];
    default:
      return sale;
  }
}

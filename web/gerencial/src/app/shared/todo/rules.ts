import type { Schema } from '../../core/api/api';
import type { Todo } from '@erp/comum/core/modules';
import { formatMoney } from '@erp/comum/core/format';
import { blockFor } from '@erp/comum/catalog/blocks';

// As regras de "Para resolver", usadas na tela inicial (cada módulo traz as suas) e no Resumo da Gestão.

/** Menor aparece primeiro. Um pedido parado é um cliente esperando: vem antes dos preços. */
export const RANK = {
  inbound: 0,
  loss: 1,
  receipt: 1.5,
  devolution: 2,
  noPrice: 3,
  below: 4,
  empty: 5,
  blocked: 6,
} as const;

export interface Below {
  items: Schema['PricingResponse'][];
  totalCount: number;
}

const MAX = 3;

export function lossTodos(below: Below | undefined): Todo[] {
  return (below?.items ?? [])
    .filter((p) => p.currentPrice !== null && p.netCost !== null && p.currentPrice < p.netCost)
    .slice(0, MAX)
    .map((p) => ({
      rank: RANK.loss,
      title: `${p.productName} dá prejuízo`,
      note: `Perde ${formatMoney(p.netCost! - p.currentPrice!)} em cada venda`,
      action: { label: 'Mudar preço', link: ['/gestao/precos'], query: { busca: p.productName } },
    }));
}

export function belowTodos(below: Below | undefined): Todo[] {
  const total = below?.totalCount ?? 0;
  if (!total) return [];
  const names = below!.items.slice(0, 2).map((p) => p.productName);
  const more = total - names.length;
  return [
    {
      rank: RANK.below,
      title: `${total} ${total === 1 ? 'preço' : 'preços'} abaixo do recomendado`,
      note: more > 0 ? `${names.join(', ')} e mais ${more}` : names.join(' e '),
      action: { label: 'Ver preços', link: ['/gestao/precos'], query: { abaixo: '1' } },
    },
  ];
}

export function emptyTodos(
  items: Schema['StockResponse'][] | undefined,
  store: string,
  canStock: boolean,
): Todo[] {
  // A API antiga ignora o filtro de zerados e devolve todos os saldos.
  return (items ?? [])
    .filter((s) => s.quantity === 0)
    .slice(0, MAX)
    .map((s) => ({
      rank: RANK.empty,
      title: `${s.productName} sem saldo`,
      note: `Zerado em ${store}`,
      action: canStock ? { label: 'Comprar', link: ['/estoque/entradas/nova'] } : undefined,
    }));
}

export function blockedTodos(
  products: Schema['ProductResponse'][] | undefined,
  companyId: number,
  canCatalog: boolean,
): Todo[] {
  return (products ?? [])
    .flatMap((product) => {
      const block = blockFor(product, 'Sale', companyId);
      return block ? [{ product, block }] : [];
    })
    .slice(0, MAX)
    .map(({ product, block }) => ({
      rank: RANK.blocked,
      title: `${product.name} com venda bloqueada`,
      note: block.reason ? `Motivo: ${block.reason}` : 'Sem motivo informado',
      action: canCatalog
        ? { label: 'Ver produto', link: ['/catalogo/produtos', String(product.id)] }
        : undefined,
    }));
}

export function inboundTodos(count: number | undefined, canIntegrations: boolean): Todo[] {
  if (!count) return [];
  return [
    {
      rank: RANK.inbound,
      title: `${count} ${count === 1 ? 'pedido com erro' : 'pedidos com erro'}`,
      note: 'De lojas virtuais e vendedores',
      action: canIntegrations
        ? { label: 'Ver pedidos', link: ['/integracoes'], query: { problemas: '1' } }
        : undefined,
    },
  ];
}

export interface TodoSources {
  store: string;
  companyId: number;
  below?: Below;
  empty?: Schema['StockResponse'][];
  blocked?: Schema['ProductResponse'][];
  /** Pedidos de canais com erro ou pendência. */
  inbound?: number;
  can: { stock: boolean; catalog: boolean; integrations: boolean };
}

/** Na ordem de urgência. */
export const byRank = (todos: Todo[]): Todo[] => [...todos].sort((a, b) => a.rank - b.rank);

/** A lista do Resumo. */
export const todos = (s: TodoSources): Todo[] =>
  byRank([
    ...lossTodos(s.below),
    ...inboundTodos(s.inbound, s.can.integrations),
    ...belowTodos(s.below),
    ...emptyTodos(s.empty, s.store, s.can.stock),
    ...blockedTodos(s.blocked, s.companyId, s.can.catalog),
  ]);

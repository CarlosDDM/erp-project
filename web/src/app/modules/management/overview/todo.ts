import type { Schema } from '../../../core/api/api';
import { formatMoney } from '../../../core/format';
import { blockFor } from '../../../shared/catalog/blocks';

/** Uma linha de "Para resolver": o problema e onde resolver. */
export interface Todo {
  title: string;
  note: string;
  action?: { label: string; link: string[]; query?: Record<string, string> };
}

export interface TodoSources {
  store: string;
  companyId: number;
  below?: { items: Schema['PricingResponse'][]; totalCount: number };
  empty?: Schema['StockResponse'][];
  blocked?: Schema['ProductResponse'][];
  /** Pedidos de canais com erro ou pendência. */
  inbound?: number;
  can: { stock: boolean; catalog: boolean; integrations: boolean };
}

const MAX = 3;

/** Prejuízo primeiro, depois preços baixos, faltas e bloqueios. */
export function todos({
  store,
  companyId,
  below,
  empty,
  blocked,
  inbound,
  can,
}: TodoSources): Todo[] {
  const losses = (below?.items ?? []).filter(
    (p) => p.currentPrice !== null && p.netCost !== null && p.currentPrice < p.netCost,
  );
  const list: Todo[] = losses.slice(0, MAX).map((p) => ({
    title: `${p.productName} dá prejuízo`,
    note: `Perde ${formatMoney(p.netCost! - p.currentPrice!)} em cada venda`,
    action: { label: 'Mudar preço', link: ['/gestao/precos'], query: { busca: p.productName } },
  }));

  // Um pedido parado é um cliente esperando: vem antes dos preços.
  if (inbound)
    list.unshift({
      title: `${inbound} ${inbound === 1 ? 'pedido com erro' : 'pedidos com erro'}`,
      note: 'De lojas virtuais e vendedores',
      action: can.integrations
        ? { label: 'Ver pedidos', link: ['/integracoes'], query: { problemas: '1' } }
        : undefined,
    });

  const total = below?.totalCount ?? 0;
  if (total) {
    const names = below!.items.slice(0, 2).map((p) => p.productName);
    const more = total - names.length;
    list.push({
      title: `${total} ${total === 1 ? 'preço' : 'preços'} abaixo do recomendado`,
      note: more > 0 ? `${names.join(', ')} e mais ${more}` : names.join(' e '),
      action: { label: 'Ver preços', link: ['/gestao/precos'], query: { abaixo: '1' } },
    });
  }

  // A API antiga ignora o filtro de zerados e devolve todos os saldos.
  for (const s of (empty ?? []).filter((s) => s.quantity === 0).slice(0, MAX))
    list.push({
      title: `${s.productName} sem saldo`,
      note: `Zerado em ${store}`,
      action: can.stock ? { label: 'Comprar', link: ['/estoque/compras/nova'] } : undefined,
    });

  const here = (blocked ?? []).flatMap((p) => {
    const block = blockFor(p, 'Sale', companyId);
    return block ? [{ product: p, block }] : [];
  });
  for (const { product, block } of here.slice(0, MAX))
    list.push({
      title: `${product.name} com venda bloqueada`,
      note: block.reason ? `Motivo: ${block.reason}` : 'Sem motivo informado',
      action: can.catalog
        ? { label: 'Ver produto', link: ['/catalogo/produtos', String(product.id)] }
        : undefined,
    });

  return list;
}

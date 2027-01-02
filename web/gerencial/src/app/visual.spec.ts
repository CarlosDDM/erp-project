import { describe, expect, it } from 'vitest';
import { blockBadge } from './modules/catalog/products/block-badge';
import { badgeOf } from './modules/integrations/labels';
import { shortcuts } from './modules/integrations/orders/shortcuts';
import { todos } from './shared/todo/rules';

describe('textos e contas das telas', () => {
  it('um selo só quando venda e entrada estão bloqueadas', () => {
    const block = (type: 'Sale' | 'StockEntry') => ({ type, companyId: null, reason: null });
    expect(blockBadge({ blocks: [block('Sale'), block('StockEntry')] } as never)).toBe(
      'Venda e entrada bloqueadas',
    );
    expect(blockBadge({ blocks: [] } as never)).toBeNull();
  });

  it('o resumo lista prejuízo, preços baixos, faltas e bloqueios', () => {
    const list = todos({
      store: 'Centro',
      companyId: 1,
      below: {
        totalCount: 1,
        items: [{ productName: 'Café', currentPrice: 10, netCost: 11.4 } as never],
      },
      // A API antiga devolve todos os saldos: só os zerados contam.
      empty: [
        { productName: 'Sabão', quantity: 0 } as never,
        { productName: 'Arroz', quantity: 3 } as never,
      ],
      blocked: [
        { id: 4, name: 'Suco', blocks: [{ type: 'Sale', companyId: 1, reason: 'lote' }] } as never,
        { id: 5, name: 'Outro', blocks: [{ type: 'Sale', companyId: 2, reason: null }] } as never,
      ],
      can: { stock: true, catalog: false, integrations: true },
    });
    expect(list.map((t) => t.title)).toEqual([
      'Café dá prejuízo',
      '1 preço abaixo do recomendado',
      'Sabão sem saldo',
      'Suco com venda bloqueada',
    ]);
    expect(list[0].note).toBe('Perde R$ 1,40 em cada venda');
    expect(list[3].action).toBeUndefined();
  });

  it('o pedido com erro vem primeiro no resumo, com o atalho só para quem tem o módulo', () => {
    const list = (integrations: boolean) =>
      todos({
        store: 'Centro',
        companyId: 1,
        inbound: 2,
        empty: [{ productName: 'Sabão', quantity: 0 } as never],
        can: { stock: true, catalog: true, integrations },
      });
    expect(list(true)[0]).toMatchObject({
      title: '2 pedidos com erro',
      action: { link: ['/integracoes'], query: { problemas: '1' } },
    });
    expect(list(false)[0].action).toBeUndefined();
  });

  it('cada erro de pedido leva à tela que corrige', () => {
    const context = { channelId: 3, saleId: 7, productName: 'Café' };
    const links = (code: string, productId: number | null = 9) =>
      shortcuts({ code, productId } as never, context).map((s) => s.link.join('/'));
    expect(links('ProductNotFound')[0]).toBe('/catalogo/produtos/novo');
    expect(links('SaleBlocked')).toEqual(['/catalogo/produtos/9']);
    expect(links('PaymentNotMapped')).toEqual(['/integracoes/canais']);
    expect(links('InsufficientStock')).toContain('/estoque');
    expect(links('ChangedAfterSale')).toEqual(['/vendas']);
    expect(shortcuts({ code: 'ProductWithoutPrice' } as never, context)[0].query).toEqual({
      busca: 'Café',
    });
  });

  it('o pedido que precisa de conferência aparece assim antes da situação', () => {
    expect(badgeOf({ status: 'Completed', needsReview: true }).label).toBe('Conferir');
    expect(badgeOf({ status: 'Failed', needsReview: false }).label).toBe('Com erro');
  });
});

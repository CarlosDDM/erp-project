import { HttpErrorResponse } from '@angular/common/http';
import { describe, expect, it } from 'vitest';
import { ApiError } from './core/api/api';
import { blockBadge } from './modules/catalog/block-badge';
import { badgeOf } from './modules/integrations/labels';
import { shortcuts } from './modules/integrations/shortcuts';
import { todos } from './modules/management/overview/todo';
import { noteSuggestions } from './modules/pdv/components/quick-pay';
import { departmentColor, departmentIndex } from './shared/catalog/departments';
import { differenceText } from './shared/sales/closing-table';

describe('textos e contas das telas', () => {
  it('diz quanto faltou ou sobrou no caixa', () => {
    expect(differenceText(-1.5)).toBe('Faltaram R$ 1,50');
    expect(differenceText(2)).toBe('Sobraram R$ 2,00');
    expect(differenceText(0)).toBe('Conferido');
  });

  it('sugere as notas que cobrem a venda, sem repetir o valor exato', () => {
    expect(noteSuggestions(81.45)).toEqual([85, 90, 100, 200]);
    expect(noteSuggestions(100)).toEqual([200]);
    expect(noteSuggestions(7)).toEqual([10, 20, 50, 100]);
  });

  it('o erro inesperado mostra o código para o suporte', () => {
    const error = ApiError.from(
      new HttpErrorResponse({
        status: 500,
        error: { message: 'Ocorreu um erro inesperado.', traceId: 'abc-123' },
      }),
    );
    expect(error.text).toBe('Ocorreu um erro inesperado. Código para o suporte: abc-123');
  });

  it('a categoria herda a cor e o nome do departamento', () => {
    const node = (id: number, name: string, children: never[] = []) =>
      ({ id, name, level: 'Department', markupPercent: null, children }) as never;
    const index = departmentIndex([node(3, 'Frios', [node(9, 'Queijos') as never])]);
    expect(index.get(9)).toEqual({ id: 3, name: 'Frios', color: departmentColor(3) });
    expect(departmentColor(11)).toBe(departmentColor(3));
  });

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

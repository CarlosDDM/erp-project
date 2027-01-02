import { settle } from '../modules/pdv/components/payment';
import { apportion, noteTotals } from '../modules/stock/receipt-cost';
import { flatten } from '../shared/catalog/category-tree';
import { parseEntry } from '../shared/catalog/product-search';
import { parseNumber } from '../ui/number-input';
import { ApiError, buildUrl, cleanQuery } from './api/api';
import { toInstants } from './dates';
import { HttpErrorResponse } from '@angular/common/http';

describe('leitura de produto', () => {
  it.each([
    ['789', null, '789'],
    ['3*789', 3, '789'],
    [' 0,5 * queijo ', 0.5, 'queijo'],
    ['1,2345*x', null, '1,2345*x'],
    ['', null, ''],
  ])('%s', (text, quantity, term) => {
    expect(parseEntry(text as string)).toEqual({ quantity, term });
  });
});

describe('pagamento', () => {
  it('soma em centavos, sem erro de arredondamento', () => {
    expect(
      settle(0.3, [
        { method: 'Cash', amount: 0.1 },
        { method: 'Pix', amount: 0.2 },
      ]),
    ).toEqual({ left: 0, change: 0 });
  });
  it('separa o que falta do troco', () => {
    expect(settle(51.5, [{ method: 'Pix', amount: 20 }])).toEqual({ left: 31.5, change: 0 });
    expect(settle(51.5, [{ method: 'Cash', amount: 70 }])).toEqual({ left: 0, change: 18.5 });
  });
});

describe('número digitado', () => {
  it.each([
    ['1,5', 1.5],
    ['1.5', 1.5],
    ['1,', 1],
    ['0,001', 0.001],
    ['1,2345', null],
    ['abc', null],
    ['', null],
    ['1,2,3', null],
  ])('%s', (text, value) => {
    expect(parseNumber(text as string, 3)).toBe(value);
  });
});

describe('custo da nota', () => {
  it('divide em centavos sem sobrar nem faltar', () => {
    expect(apportion(100, [1, 1, 1])).toEqual([33.34, 33.33, 33.33]);
    expect(apportion(90, [528, 636, 364.8, 270])).toEqual([26.42, 31.82, 18.25, 13.51]);
    expect(apportion(0, [1, 2])).toEqual([0, 0]);
  });

  it('o custo por unidade segue a conta da API', () => {
    const line = (quantity: number, unitPrice: number, packageUnits: number) => ({
      quantity,
      unitPrice,
      packageUnits,
    });
    const totals = noteTotals(
      [line(4, 132, 6), line(2, 318, 20), line(10, 36.48, 6), line(30, 9, 1)],
      { freight: 90, discount: null, addedTaxes: null },
    );

    expect([totals.products, totals.total]).toEqual([1798.8, 1888.8]);
    expect(totals.lines.map((l) => [l.units, Number(l.unitCost!.toFixed(2))])).toEqual([
      [24, 23.1],
      [40, 16.7],
      [60, 6.38],
      [30, 9.45],
    ]);
  });
});

it('árvore de categorias vira lista com caminho', () => {
  const node = (id: number, name: string, children: never[] = []) => ({
    id,
    name,
    level: 'Department' as const,
    markupPercent: null,
    children,
  });
  const rows = flatten([{ ...node(1, 'A'), children: [node(2, 'B')] }]);
  expect(rows.map((r) => [r.path, r.depth, r.parentId])).toEqual([
    ['A', 0, null],
    ['A > B', 1, 1],
  ]);
});

describe('endereço da API', () => {
  it('troca os parâmetros e recusa a falta deles', () => {
    expect(buildUrl('/api/X/{id}/y/{b}', { id: 1, b: 'a/b' })).toBe('/api/X/1/y/a%2Fb');
    expect(() => buildUrl('/api/X/{id}')).toThrow();
  });
  it('descarta filtros vazios, mas mantém zero e falso', () => {
    expect(cleanQuery({ a: null, b: undefined, c: '', d: 0, e: false })).toEqual({
      d: '0',
      e: 'false',
    });
  });
});

it('erro da API vira mensagem para a tela', () => {
  const from = (status: number, error: unknown) =>
    ApiError.from(new HttpErrorResponse({ status, error })).text;
  expect(from(409, { message: 'Já existe.' })).toBe('Já existe.');
  expect(from(400, { message: 'Falha.', errors: ['Nome obrigatório.', 'Preço inválido.'] })).toBe(
    'Nome obrigatório. Preço inválido.',
  );
  expect(from(0, null)).toContain('Sem conexão');
  expect(from(500, '<html>')).toBe('Não foi possível concluir a operação.');
});

it('o período inclui o último dia inteiro', () => {
  const { From, To } = toInstants({ from: '2026-12-01', to: '2026-12-01' });
  expect(new Date(To!).getTime() - new Date(From!).getTime()).toBe(86_399_999);
});

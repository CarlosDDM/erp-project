import { apportion, noteTotals } from './modules/stock/receipts/receipt-cost';
import { flatten } from './shared/catalog/category-tree';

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

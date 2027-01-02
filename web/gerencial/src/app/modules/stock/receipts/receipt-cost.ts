/**
 * O custo por unidade mostrado enquanto se digita a nota, com a mesma conta da API: frete, desconto e impostos
 * divididos na proporção do valor de cada linha, fechando em centavos. Quem vale é o que a API calcula.
 */
export function apportion(total: number, weights: number[]): number[] {
  const sum = weights.reduce((a, b) => a + b, 0);
  if (!total || sum <= 0) return weights.map(() => 0);

  const cents = Math.round(total * 100);
  const exact = weights.map((w) => (cents * w) / sum);
  const parts = exact.map(Math.floor);
  let left = cents - parts.reduce((a, b) => a + b, 0);

  for (const { i } of exact
    .map((value, i) => ({ i, rest: value - parts[i] }))
    .sort((a, b) => b.rest - a.rest || a.i - b.i)) {
    if (left-- <= 0) break;
    parts[i]++;
  }

  return parts.map((p) => p / 100);
}

export interface CostLine {
  /** Embalagens (ou unidades) e o preço de cada uma. */
  quantity: number | null;
  unitPrice: number | null;
  packageUnits: number;
}

export interface NoteValues {
  freight: number | null;
  discount: number | null;
  addedTaxes: number | null;
}

export const lineTotal = (l: CostLine): number =>
  Math.round((l.quantity ?? 0) * (l.unitPrice ?? 0) * 100) / 100;

export function noteTotals(lines: CostLine[], note: NoteValues) {
  const totals = lines.map(lineTotal);
  const freight = apportion(note.freight ?? 0, totals);
  const discount = apportion(note.discount ?? 0, totals);
  const added = apportion(note.addedTaxes ?? 0, totals);
  const products = totals.reduce((a, b) => a + Math.round(b * 100), 0) / 100;

  return {
    products,
    total:
      Math.round(
        (products - (note.discount ?? 0) + (note.freight ?? 0) + (note.addedTaxes ?? 0)) * 100,
      ) / 100,
    lines: lines.map((l, i) => {
      const units = (l.quantity ?? 0) * l.packageUnits;
      const real = totals[i] - discount[i] + freight[i] + added[i];
      return {
        total: totals[i],
        units,
        unitCost: units > 0 && totals[i] > 0 ? real / units : null,
      };
    }),
  };
}

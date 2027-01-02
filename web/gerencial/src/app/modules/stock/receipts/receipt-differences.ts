import type { Schema } from '../../../core/api/api';
import { formatMoney } from '@erp/comum/core/format';

type Line = Schema['ReceiptLineResponse'];

const qty = (value: number): string => value.toLocaleString('pt-BR', { maximumFractionDigits: 3 });

export interface Difference {
  text: string;
  tone: 'bad' | 'info';
}

/** As diferenças de um item, como aparecem nos selos. */
export function differences(line: Line): Difference[] {
  if (line.productId === null) return [{ text: 'Não identificado', tone: 'info' }];
  if (!line.expected) return [{ text: 'Fora da nota', tone: 'info' }];

  const list: Difference[] = [];
  const gap = line.counted - line.expected;
  if (gap < 0) list.push({ text: `${gap === -1 ? 'Falta' : 'Faltam'} ${qty(-gap)}`, tone: 'bad' });
  if (gap > 0) list.push({ text: `${gap === 1 ? 'Sobra' : 'Sobram'} ${qty(gap)}`, tone: 'info' });
  if (line.damaged)
    list.push({
      text: `${qty(line.damaged)} ${line.damaged === 1 ? 'avariado' : 'avariados'}`,
      tone: 'bad',
    });
  return list;
}

export const matches = (line: Line): boolean => differences(line).length === 0;

/** O que já foi decidido sobre o item. */
export function decided(line: Line): string | null {
  const d = line.decision;
  if (!d) return null;
  if (d.action === 'Return') return 'Devolver';
  const cost = d.unitCost ? `, custo ${formatMoney(d.unitCost)}` : '';
  return d.action === 'Enter'
    ? `Entrada de ${qty(line.good)}${cost}`
    : `Aceito ${qty(line.good)}${cost}`;
}

/** "6 de Refrigerante que faltaram (R$ 36,48) e 2 de Café avariados (R$ 31,80)". */
export function chargeText(lines: Line[]): string {
  const parts = lines
    .filter((l) => l.charge > 0)
    .map((l) => {
      const units = l.expected - l.good;
      const what =
        l.damaged === 0
          ? 'que faltaram'
          : l.counted >= l.expected
            ? 'avariados'
            : 'entre falta e avaria';
      return `${qty(units)} de ${l.name} ${what} (${formatMoney(l.charge)})`;
    });
  return parts.length > 1 ? `${parts.slice(0, -1).join(', ')} e ${parts.at(-1)}` : (parts[0] ?? '');
}

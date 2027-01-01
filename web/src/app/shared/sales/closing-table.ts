import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import type { Schema } from '../../core/api/api';
import { FORMATS, formatMoney } from '../../core/format';

/** Diferença do caixa em palavras: "Faltaram R$ 1,50". */
export function differenceText(difference: number): string {
  if (!difference) return 'Conferido';
  return `${difference < 0 ? 'Faltaram' : 'Sobraram'} ${formatMoney(Math.abs(difference))}`;
}

@Component({
  selector: 'app-closing-table',
  imports: [FORMATS],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<div class="box">
    <table class="list">
      <thead>
        <tr>
          <th>Forma</th>
          <th class="num">Esperado</th>
          <th class="num">Contado</th>
          <th class="num">Diferença</th>
        </tr>
      </thead>
      <tbody>
        @for (c of session().closings; track c.method) {
          <tr>
            <th class="m-title">{{ c.method | label }}</th>
            <td class="num" data-label="Esperado">{{ c.expected | money }}</td>
            <td class="num" data-label="Contado">{{ c.counted | money }}</td>
            <td
              class="num strong m-value"
              [class.bad]="c.difference < 0"
              [class.good]="c.difference > 0"
            >
              {{ c.difference | money }}
            </td>
          </tr>
        }
        <tr class="total">
          <th colspan="3" class="m-title">Diferença total</th>
          <td class="num m-value" data-testid="diferenca">
            {{ session().totalDifference | money }}
          </td>
        </tr>
      </tbody>
    </table>
  </div>`,
})
export class ClosingTable {
  readonly session = input.required<Schema['CashSessionResponse']>();
}

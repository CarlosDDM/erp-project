import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import type { Schema } from '../../core/api/api';
import { FORMATS } from '../../core/format';

@Component({
  selector: 'app-closing-table',
  imports: [FORMATS],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<div class="scroll">
    <table>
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
            <td>{{ c.method | label }}</td>
            <td class="num">{{ c.expected | money }}</td>
            <td class="num">{{ c.counted | money }}</td>
            <td class="num strong" [class.bad]="c.difference < 0" [class.good]="c.difference > 0">
              {{ c.difference | money }}
            </td>
          </tr>
        }
        <tr class="total">
          <td colspan="3">Diferença total</td>
          <td class="num" data-testid="diferenca">{{ session().totalDifference | money }}</td>
        </tr>
      </tbody>
    </table>
  </div>`,
})
export class ClosingTable {
  readonly session = input.required<Schema['CashSessionResponse']>();
}

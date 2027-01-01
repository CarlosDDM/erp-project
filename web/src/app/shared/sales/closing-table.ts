import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import type { Schema } from '../../core/api/api';
import { FORMATS, formatMoney } from '../../core/format';

/** Diferença do caixa em palavras: "Faltaram R$ 1,50". */
export function differenceText(difference: number): string {
  if (!difference) return 'Conferido';
  return `${difference < 0 ? 'Faltaram' : 'Sobraram'} ${formatMoney(Math.abs(difference))}`;
}

/** O resultado de um caixa fechado. Sem o que comparar, nunca fala em diferença. */
export function closingResult(
  session: Pick<
    Schema['CashSessionResponse'],
    'countsOnClose' | 'openingKnown' | 'totalDifference'
  >,
): string {
  if (!session.countsOnClose) return 'Sem contagem';
  if (session.totalDifference == null) return 'Sem comparação';
  const text = differenceText(session.totalDifference);
  return session.openingKnown ? text : `${text}, fora o dinheiro`;
}

@Component({
  selector: 'app-closing-table',
  imports: [FORMATS],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `@if (!session().closings.length) {
      <p class="soft">Nenhum recebimento neste caixa.</p>
    } @else {
      <div class="box">
        <table class="list">
          <thead>
            <tr>
              <th>Forma</th>
              @if (session().countsOnClose) {
                <th class="num">Esperado</th>
                <th class="num">Contado</th>
                <th class="num">Diferença</th>
              } @else {
                <th class="num">Total</th>
              }
            </tr>
          </thead>
          <tbody>
            @for (c of session().closings; track c.method) {
              <tr>
                <th class="m-title">{{ c.method | label }}</th>
                @if (session().countsOnClose) {
                  <td class="num" data-label="Esperado">{{ c.expected | money }}</td>
                  <td class="num" data-label="Contado">{{ c.counted | money }}</td>
                  <td
                    class="num strong m-value"
                    [class.bad]="(c.difference ?? 0) < 0"
                    [class.good]="(c.difference ?? 0) > 0"
                  >
                    {{ c.difference === null ? 'Sem comparação' : (c.difference | money) }}
                  </td>
                } @else {
                  <td class="num strong m-value">{{ c.expected | money }}</td>
                }
              </tr>
            }
            @if (session().countsOnClose && session().totalDifference != null) {
              <tr class="total">
                <th colspan="3" class="m-title">Diferença total</th>
                <td class="num m-value" data-testid="diferenca">
                  {{ session().totalDifference | money }}
                </td>
              </tr>
            }
          </tbody>
        </table>
      </div>
    }`,
})
export class ClosingTable {
  readonly session = input.required<Schema['CashSessionResponse']>();
}

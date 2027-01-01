import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import type { Schema } from '../../../core/api/api';
import { FORMATS } from '../../../core/format';
import { lineName, packagesOf } from '../../../shared/catalog/packaging';

/** Cupom simples, sem valor fiscal. É a única parte que sai na impressão. */
@Component({
  selector: 'app-receipt',
  imports: [FORMATS],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `@if (order(); as o) {
    <div class="print">
      <p class="c">
        <b>{{ o.companyName }}</b><br />Venda {{ o.id }}, {{ o.paidAt | when }}<br />Operador:
        {{ o.userName }}
      </p>
      <table>
        <tbody>
          @for (i of o.items; track i.id) {
            <tr>
              <td>
                {{ name(i) }}<br />{{ packages(i) | qty }} x {{ i.unitPrice | money }}
                @if (i.discount) {
                  , desconto {{ i.discount | money }}
                }
              </td>
              <td class="num">{{ i.total | money }}</td>
            </tr>
          }
          <tr class="total">
            <td>Total</td>
            <td class="num">{{ o.amount | money }}</td>
          </tr>
          @for (p of o.payments; track p.id) {
            <tr>
              <td>{{ p.method | label }}</td>
              <td class="num">{{ p.receivedAmount | money }}</td>
            </tr>
          }
          @if (o.change) {
            <tr>
              <td>Troco</td>
              <td class="num">{{ o.change | money }}</td>
            </tr>
          }
        </tbody>
      </table>
      <p class="c">Sem valor fiscal</p>
    </div>
  }`,
  styles: `
    .print {
      max-height: 300px;
      overflow: auto;
      padding: 16px;
      border-radius: 8px;
      background: var(--bg);
      font-size: 14px;
    }
    .c {
      text-align: center;
      margin: 8px 0;
    }
    td {
      padding: 6px 0;
    }
    @media print {
      .print {
        max-height: none;
        background: #fff;
      }
    }
  `,
})
export class Receipt {
  readonly order = input.required<Schema['OrderResponse']>();
  protected readonly name = lineName;
  protected readonly packages = packagesOf;
}

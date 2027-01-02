import {
  ChangeDetectionStrategy,
  Component,
  inject,
  input,
  linkedSignal,
  signal,
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import type { Schema } from '../../../core/api/api';
import { lastDays, toInstants } from '@erp/comum/core/dates';
import { FORMATS } from '@erp/comum/core/format';
import { load } from '@erp/comum/core/load';
import { UI } from '@erp/comum/ui';
import { PeriodFilter } from '@erp/comum/ui/period';
import { StockService } from './stock.service';

@Component({
  selector: 'app-stock-movements',
  imports: [UI, FORMATS, FormsModule, PeriodFilter],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<ui-filters
      ><ui-period [(value)]="period" /><ui-field label="Tipo"
        ><select [(ngModel)]="type">
          <option [ngValue]="undefined">Tipo</option>
          @for (t of types; track t) {
            <option [ngValue]="t">{{ t | label }}</option>
          }
        </select></ui-field
      ></ui-filters
    >
    <ui-load [of]="movements">
      @if (movements.data(); as list) {
        @if (list.items.length) {
          <div class="box">
            <table class="list">
              <thead>
                <tr>
                  <th>Data</th>
                  <th>Produto</th>
                  <th>Loja</th>
                  <th>Tipo</th>
                  <th class="num">Quantidade</th>
                  <th>Quem</th>
                  <th>Origem</th>
                </tr>
              </thead>
              <tbody>
                @for (m of list.items; track m.id) {
                  <tr>
                    <td class="m-sub">{{ m.createdAt | when }}</td>
                    <th class="m-title">{{ m.productName }}</th>
                    <td class="m-hide">{{ m.companyName }}</td>
                    <td class="m-tag">{{ m.type | label }}</td>
                    <td
                      class="num strong m-value"
                      [class.bad]="m.quantity < 0"
                      [class.good]="m.quantity > 0"
                    >
                      {{ m.quantity > 0 ? '+' : '' }}{{ m.quantity | qty }}
                    </td>
                    <td class="m-hide">{{ m.userName }}</td>
                    <td data-label="Origem">{{ origin(m) }}</td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
          <ui-pagination [total]="list.totalCount" [size]="size" [(page)]="page" />
        } @else {
          <ui-empty text="Nenhuma movimentação neste período." />
        }
      }
    </ui-load>`,
})
export class StockMovements {
  readonly companyId = input<number | null>(null);
  private readonly stockService = inject(StockService);
  protected readonly size = 20;
  protected readonly types: Schema['StockMovementType'][] = [
    'Purchase',
    'Sale',
    'Devolution',
    'Adjustment',
    'TransferIn',
    'TransferOut',
    'SaleCancellation',
  ];
  protected readonly period = signal(lastDays(30));
  protected readonly type = signal<Schema['StockMovementType'] | undefined>(undefined);
  protected readonly page = linkedSignal(() => {
    this.companyId();
    this.period();
    this.type();
    return 1;
  });
  protected readonly movements = load(
    () => ({
      CompanyId: this.companyId() ?? undefined,
      Type: this.type(),
      Page: this.page(),
      PageSize: this.size,
      ...toInstants(this.period()),
    }),
    (query) => this.stockService.movements(query),
  );
  reload(): void {
    this.movements.reload();
  }

  protected origin(m: Schema['StockMovementResponse']): string {
    if (m.orderId) return `Venda ${m.orderId}`;
    if (m.devolutionId) return `Devolução ${m.devolutionId}`;
    if (m.transferId) return `Transferência ${m.transferId}`;
    if (m.purchasingId) return `Compra ${m.purchasingId}`;
    return m.reason ?? '';
  }
}

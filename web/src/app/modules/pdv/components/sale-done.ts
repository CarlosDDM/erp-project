import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { UI } from '../../../ui';
import type { Order } from '../services/sale.store';
import { Receipt } from './receipt';
import { TotalTag } from './total-tag';

@Component({
  selector: 'app-sale-done',
  imports: [UI, Receipt, TotalTag],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<div class="stack">
    <app-total-tag
      [value]="order().change"
      [label]="order().change ? 'Entregue de troco' : 'Sem troco'"
    /><app-receipt [order]="order()" />
    <div class="row end">
      <button uiButton kind="secondary" type="button" (click)="print()">Imprimir</button
      ><button uiButton type="button" data-testid="nova-venda" (click)="next.emit()">
        Nova venda
      </button>
    </div>
  </div>`,
})
export class SaleDone {
  readonly order = input.required<Order>();
  readonly next = output<void>();
  protected print(): void {
    window.print();
  }
}

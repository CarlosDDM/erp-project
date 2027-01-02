import { ChangeDetectionStrategy, Component, inject, output } from '@angular/core';
import { FORMATS } from '@erp/comum/core/format';
import { UI } from '@erp/comum/ui';
import { SaleStore } from '../services/sale.store';

@Component({
  selector: 'app-held-sales',
  imports: [UI, FORMATS],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<ul>
    @for (h of sale.held(); track h.id) {
      <li>
        <span
          >Venda {{ h.id }}<small class="soft"> {{ h.createdAt | when }}</small></span
        ><b>{{ h.amount | money }}</b
        ><button uiButton kind="secondary" type="button" (click)="chosen.emit(h.id)">
          Retomar
        </button>
      </li>
    }
  </ul>`,
  styles:
    'ul { margin: 0; padding: 0; list-style: none; } li { display: flex; align-items: center; gap: 16px; padding: 10px 0; border-bottom: 1px solid var(--line); } li span { flex: 1; }',
})
export class HeldSales {
  protected readonly sale = inject(SaleStore);
  readonly chosen = output<number>();
}

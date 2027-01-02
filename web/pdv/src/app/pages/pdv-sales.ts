import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { Session } from '@erp/comum/core/session';
import { OrderList } from '@erp/comum/sales/order-list';
import { UI } from '@erp/comum/ui';

@Component({
  selector: 'app-pdv-sales',
  imports: [UI, OrderList],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<ui-page-header
      title="Histórico"
      text="Vendas desta loja. Abra uma para cancelar ou devolver itens."
    /><app-order-list [fixedCompany]="session.current.companyId" />`,
  styles:
    ':host { display: block; min-height: 100%; padding: 24px; background: var(--surface); } @media (max-width: 600px) { :host { padding: 16px 12px; } }',
})
export class PdvSales {
  protected readonly session = inject(Session);
}

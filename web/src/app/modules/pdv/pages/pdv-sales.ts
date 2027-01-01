import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { Session } from '../../../core/session';
import { OrderList } from '../../../shared/sales/order-list';
import { UI } from '../../../ui';

@Component({
  selector: 'app-pdv-sales',
  imports: [UI, OrderList],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<ui-page-header
      title="Vendas desta loja"
      text="Abra uma venda para cancelar ou devolver itens."
    /><app-order-list [fixedCompany]="session.current.companyId" />`,
  styles: ':host { display: block; padding: 24px; }',
})
export class PdvSales {
  protected readonly session = inject(Session);
}

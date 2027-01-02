import { ChangeDetectionStrategy, Component, signal } from '@angular/core';
import { OrderList } from '@erp/comum/sales/order-list';
import { CompanySelect } from '../../shared/stores/company-select';
import { UI } from '@erp/comum/ui';

@Component({
  selector: 'app-orders',
  imports: [UI, OrderList, CompanySelect],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<ui-page-header
      title="Vendas"
      text="Cancelar ou devolver uma venda do PDV exige um caixa aberto na loja dela."
    /><app-order-list [chosenCompany]="company()">
      <ui-field label="Loja"
        ><app-company-select empty="Todas as lojas" [(value)]="company"
      /></ui-field>
    </app-order-list>`,
})
export class Orders {
  protected readonly company = signal<number | null>(null);
}

import { ChangeDetectionStrategy, Component } from '@angular/core';
import { OrderList } from '../../shared/sales/order-list';
import { UI } from '../../ui';

@Component({
  selector: 'app-orders',
  imports: [UI, OrderList],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template:
    '<ui-page-header title="Vendas" text="Cancelar ou devolver uma venda do PDV exige um caixa aberto na loja dela." /><app-order-list />',
})
export class Orders {}

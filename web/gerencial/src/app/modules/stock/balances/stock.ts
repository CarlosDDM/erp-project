import { ChangeDetectionStrategy, Component, inject, signal, viewChild } from '@angular/core';
import { Session } from '@erp/comum/core/session';
import { CompanySelect } from '../../../shared/stores/company-select';
import { UI } from '@erp/comum/ui';
import { Tabs } from '@erp/comum/ui/tabs';
import { StockAdjustForm } from './stock-adjust-form';
import { StockBalances } from './stock-balances';
import { StockMovements } from './stock-movements';

@Component({
  selector: 'app-stock',
  imports: [UI, Tabs, CompanySelect, StockBalances, StockMovements, StockAdjustForm],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<ui-page-header title="Estoque"
      ><app-company-select
        class="store"
        label="Loja"
        empty="Todas as lojas"
        [(value)]="company"
      /><button uiButton type="button" (click)="adjusting.set(true)">
        Ajustar estoque
      </button></ui-page-header
    ><ui-tabs [tabs]="tabs" [(active)]="tab" />
    @if (tab() === 'saldo') {
      <app-stock-balances [companyId]="company()" />
    } @else {
      <app-stock-movements [companyId]="company()" />
    }
    @if (adjusting()) {
      <ui-dialog title="Ajustar estoque" [width]="480" (closed)="adjusting.set(false)"
        ><app-stock-adjust-form (saved)="saved()"
      /></ui-dialog>
    }`,
  styles: '.store { width: auto; }',
})
export class Stock {
  protected readonly tabs = [
    { id: 'saldo', label: 'Saldo' },
    { id: 'historico', label: 'Movimentações' },
  ];
  protected readonly tab = signal('saldo');
  protected readonly company = signal<number | null>(inject(Session).current.companyId);
  protected readonly adjusting = signal(false);
  private readonly balances = viewChild(StockBalances);
  private readonly movements = viewChild(StockMovements);
  protected saved(): void {
    this.adjusting.set(false);
    this.balances()?.reload();
    this.movements()?.reload();
  }
}

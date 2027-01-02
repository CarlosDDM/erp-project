import { ChangeDetectionStrategy, Component, computed, signal } from '@angular/core';
import { lastDays } from '@erp/comum/core/dates';
import { CategorySelect } from '../../../shared/catalog/category-select';
import { CompanySelect } from '../../../shared/stores/company-select';
import { UI } from '@erp/comum/ui';
import { PeriodFilter } from '@erp/comum/ui/period';
import { Tabs } from '@erp/comum/ui/tabs';
import { AbcReport } from './abc-report';
import { InventoryReport } from './inventory-report';
import type { ReportFilter } from './report-filter';
import { SalesReport } from './sales-report';

@Component({
  selector: 'app-reports',
  imports: [
    UI,
    Tabs,
    PeriodFilter,
    CompanySelect,
    CategorySelect,
    SalesReport,
    AbcReport,
    InventoryReport,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<ui-page-header title="Relatórios" /><ui-tabs [tabs]="tabs" [(active)]="tab" />
    <ui-filters>
      @if (tab() !== 'estoque') {
        <ui-period [(value)]="period" />
      }
      <ui-field label="Loja"
        ><app-company-select empty="Todas as lojas" [(value)]="company" /></ui-field
      ><ui-field label="Categoria"><app-category-select [(value)]="category" /></ui-field
    ></ui-filters>
    @switch (tab()) {
      @case ('vendas') {
        <app-sales-report [filter]="filter()" />
      }
      @case ('abc') {
        <app-abc-report [filter]="filter()" />
      }
      @case ('estoque') {
        <app-inventory-report [filter]="filter()" />
      }
    }`,
})
export class Reports {
  protected readonly tabs = [
    { id: 'vendas', label: 'Vendas' },
    { id: 'abc', label: 'Curva ABC' },
    { id: 'estoque', label: 'Estoque e custos' },
  ];
  protected readonly tab = signal('vendas');
  protected readonly period = signal(lastDays(30));
  protected readonly company = signal<number | null>(null);
  protected readonly category = signal<number | null>(null);
  protected readonly filter = computed<ReportFilter>(() => ({
    period: this.period(),
    companyId: this.company(),
    categoryId: this.category(),
  }));
}

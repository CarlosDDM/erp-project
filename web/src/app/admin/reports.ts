import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Api, Schema, cleanQuery } from '../core/api/api';
import { lastDays } from '../core/dates';
import { FORMATS } from '../core/format';
import { load } from '../core/load';
import { CategorySelect } from '../shared/category-select';
import { CompanySelect } from '../shared/company-select';
import { UI } from '../ui';
import { PeriodFilter } from '../ui/period';
import { Stat } from '../ui/stat';
import { Tabs } from '../ui/tabs';

type SalesGroup = Schema['SalesGroupBy'];

@Component({
  selector: 'app-reports',
  imports: [UI, FORMATS, FormsModule, Tabs, Stat, PeriodFilter, CompanySelect, CategorySelect],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<ui-page-header title="Relatórios"
      ><a uiButton kind="secondary" [href]="csv()" download>Baixar para o Excel</a></ui-page-header
    ><ui-tabs [tabs]="tabs" [(active)]="tab" />
    <div class="row filters">
      @if (tab() !== 'estoque') {
        <ui-period [(value)]="period" />
      }
      <ui-field label="Loja"
        ><app-company-select empty="Todas as lojas" [(value)]="company" /></ui-field
      ><ui-field label="Categoria"><app-category-select [(value)]="category" /></ui-field>
      @if (tab() === 'estoque') {
        <ui-field label="Agrupar por"
          ><select name="ig" [(ngModel)]="inventoryGroup">
            @for (g of inventoryGroups; track g) {
              <option [ngValue]="g">{{ g | label }}</option>
            }
          </select></ui-field
        ><ui-field label="Juros ao mês (%)" hint="Para o custo financeiro"
          ><ui-number [decimals]="2" testId="juros" [(value)]="rate"
        /></ui-field>
      } @else {
        <ui-field label="Agrupar por"
          ><select name="sg" [ngModel]="group()" (ngModelChange)="salesGroup.set($event)">
            @for (g of groups(); track g) {
              <option [ngValue]="g">{{ g | label }}</option>
            }
          </select></ui-field
        >
      }
      @if (tab() === 'abc') {
        <ui-field label="Classificar por"
          ><select name="metric" [(ngModel)]="metric">
            @for (m of metrics; track m) {
              <option [ngValue]="m">{{ m | label }}</option>
            }
          </select></ui-field
        >
      }
    </div>

    @switch (tab()) {
      @case ('vendas') {
        <ui-load [of]="sales">
          @if (sales.data(); as r) {
            @if (r.rows.length) {
              <div class="scroll">
                <table>
                  <thead>
                    <tr>
                      <th>{{ r.groupBy | label }}</th>
                      <th class="num">Quantidade</th>
                      <th class="num">% qtd.</th>
                      <th class="num">Faturamento</th>
                      <th class="num">% fat.</th>
                      <th class="num">Custo líquido</th>
                      <th class="num">Lucro</th>
                      <th class="num">Margem</th>
                      <th class="num">Markup</th>
                    </tr>
                  </thead>
                  <tbody>
                    @for (l of r.rows; track $index) {
                      <tr>
                        <td class="strong">{{ name(l.name) }}</td>
                        <td class="num">{{ l.quantity | qty }}</td>
                        <td class="num">{{ l.quantityPercent | pct }}</td>
                        <td class="num">{{ l.revenue | money }}</td>
                        <td class="num share">
                          <i [style.width.%]="l.revenuePercent"></i>{{ l.revenuePercent | pct }}
                        </td>
                        <td class="num">{{ l.netCost | money }}</td>
                        <td class="num" [class.bad]="(l.profit ?? 0) < 0">
                          {{ l.profit | money }}
                        </td>
                        <td class="num">{{ l.marginPercent | pct }}</td>
                        <td class="num">{{ l.markupPercent | pct }}</td>
                      </tr>
                    }
                    <tr class="total">
                      <td>Total</td>
                      <td class="num">{{ r.total.quantity | qty }}</td>
                      <td></td>
                      <td class="num" data-testid="faturamento">{{ r.total.revenue | money }}</td>
                      <td></td>
                      <td class="num">{{ r.total.netCost | money }}</td>
                      <td class="num">{{ r.total.profit | money }}</td>
                      <td class="num">{{ r.total.marginPercent | pct }}</td>
                      <td class="num">{{ r.total.markupPercent | pct }}</td>
                    </tr>
                  </tbody>
                </table>
              </div>
              @if (r.total.revenueWithoutCost) {
                <p class="soft note">
                  {{ r.total.revenueWithoutCost | money }} vendidos sem custo conhecido ficaram fora
                  do lucro, da margem e do markup.
                </p>
              }
            } @else {
              <ui-empty text="Nenhuma venda com esses filtros." />
            }
          }
        </ui-load>
      }
      @case ('abc') {
        <ui-load [of]="abc">
          @if (abc.data(); as r) {
            @if (r.rows.length) {
              <div class="stats">
                @for (c of r.classes; track c.class) {
                  <ui-stat
                    [label]="'Classe ' + c.class"
                    [value]="c.items + (c.items === 1 ? ' item' : ' itens')"
                    [note]="(c.percent ?? 0) + '% do total'"
                  />
                }
              </div>
              <div class="scroll">
                <table>
                  <thead>
                    <tr>
                      <th>{{ r.groupBy | label }}</th>
                      <th class="num">{{ r.metric | label }}</th>
                      <th class="num">%</th>
                      <th class="num">% acumulado</th>
                      <th>Classe</th>
                    </tr>
                  </thead>
                  <tbody>
                    @for (l of r.rows; track $index) {
                      <tr>
                        <td class="strong">{{ l.name }}</td>
                        <td class="num">
                          @if (r.metric === 'Quantity') {
                            {{ l.value | qty }}
                          } @else {
                            {{ l.value | money }}
                          }
                        </td>
                        <td class="num">{{ l.percent | pct }}</td>
                        <td class="num">{{ l.accumulatedPercent | pct }}</td>
                        <td class="strong">{{ l.class ?? 'Sem custo' }}</td>
                      </tr>
                    }
                  </tbody>
                </table>
              </div>
            } @else {
              <ui-empty text="Nenhuma venda com esses filtros." />
            }
          }
        </ui-load>
      }
      @case ('estoque') {
        <ui-load [of]="inventory">
          @if (inventory.data(); as r) {
            @if (r.rows.length) {
              <div class="stats">
                <ui-stat
                  label="Custo real"
                  [value]="r.total.realCost | money"
                  note="Quanto foi pago"
                /><ui-stat
                  label="Custo líquido"
                  [value]="r.total.netCost | money"
                  note="Menos impostos recuperáveis"
                /><ui-stat
                  label="Custo financeiro"
                  [value]="r.total.financialCost | money"
                  [note]="
                    r.monthlyRatePercent == null
                      ? 'Informe os juros ao mês'
                      : 'Juros do dinheiro parado'
                  "
                /><ui-stat
                  label="Valor de venda"
                  [value]="r.total.saleValue | money"
                  note="Ao preço atual"
                />
              </div>
              <div class="scroll">
                <table>
                  <thead>
                    <tr>
                      <th>{{ r.groupBy | label }}</th>
                      <th class="num">Quantidade</th>
                      <th class="num">Custo real</th>
                      <th class="num">Custo líquido</th>
                      <th class="num">% do custo</th>
                      <th class="num">Custo financeiro</th>
                      <th class="num">Dias parado</th>
                      <th class="num">Valor de venda</th>
                      <th class="num">Lucro possível</th>
                    </tr>
                  </thead>
                  <tbody>
                    @for (l of r.rows; track $index) {
                      <tr>
                        <td class="strong">{{ l.name }}</td>
                        <td class="num">{{ l.quantity | qty }}</td>
                        <td class="num">{{ l.realCost | money }}</td>
                        <td class="num">{{ l.netCost | money }}</td>
                        <td class="num">{{ l.netCostPercent | pct }}</td>
                        <td class="num">{{ l.financialCost | money }}</td>
                        <td class="num">{{ l.averageDaysInStock | qty }}</td>
                        <td class="num">{{ l.saleValue | money }}</td>
                        <td class="num">{{ l.potentialProfit | money }}</td>
                      </tr>
                    }
                  </tbody>
                </table>
              </div>
              @if (r.total.quantityWithoutCost || r.total.quantityWithoutPrice) {
                <p class="soft note">
                  {{ r.total.quantityWithoutCost | qty }} unidades sem custo e
                  {{ r.total.quantityWithoutPrice | qty }} sem preço não entram no lucro possível.
                </p>
              }
            } @else {
              <ui-empty text="Nenhum produto em estoque com esses filtros." />
            }
          }
        </ui-load>
      }
    }`,
  styles: `
    .filters {
      align-items: flex-end;
      margin-bottom: 24px;
    }
    .stats {
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(180px, 1fr));
      gap: 24px;
      margin-bottom: 28px;
    }
    .note {
      margin-top: 12px;
    }
    .share {
      position: relative;
    }
    .share i {
      position: absolute;
      left: 0;
      bottom: 4px;
      height: 4px;
      max-width: calc(100% - 12px);
      background: var(--tag);
    }
  `,
})
export class Reports {
  private readonly api = inject(Api);
  protected readonly tabs = [
    { id: 'vendas', label: 'Vendas' },
    { id: 'abc', label: 'Curva ABC' },
    { id: 'estoque', label: 'Estoque e custos' },
  ];
  protected readonly inventoryGroups: Schema['InventoryGroupBy'][] = [
    'Department',
    'Section',
    'Category',
    'Product',
    'Brand',
    'Company',
  ];
  protected readonly metrics: Schema['AbcMetric'][] = ['Revenue', 'Profit', 'Quantity'];
  protected readonly tab = signal('vendas');
  protected readonly period = signal(lastDays(30));
  protected readonly company = signal<number | null>(null);
  protected readonly category = signal<number | null>(null);
  protected readonly salesGroup = signal<SalesGroup>('Product');
  protected readonly inventoryGroup = signal<Schema['InventoryGroupBy']>('Department');
  protected readonly metric = signal<Schema['AbcMetric']>('Revenue');
  protected readonly rate = signal<number | null>(null);

  protected readonly groups = computed<SalesGroup[]>(() => [
    'Product',
    'Category',
    'Section',
    'Department',
    'Brand',
    'Company',
    'User',
    ...(this.tab() === 'abc' ? [] : (['Day', 'Month'] as const)),
  ]);
  /** A curva ABC não aceita períodos: volta para produto. */
  protected readonly group = computed(() =>
    this.groups().includes(this.salesGroup()) ? this.salesGroup() : 'Product',
  );
  private readonly filter = computed(() => ({
    From: this.period().from || undefined,
    To: this.period().to || undefined,
    CompanyId: this.company() ?? undefined,
    CategoryId: this.category() ?? undefined,
    groupBy: this.group(),
  }));
  private readonly stockFilter = computed(() => ({
    companyId: this.company() ?? undefined,
    categoryId: this.category() ?? undefined,
    monthlyRatePercent: this.rate() ?? undefined,
    groupBy: this.inventoryGroup(),
  }));

  protected readonly sales = load(
    () => (this.tab() === 'vendas' ? this.filter() : undefined),
    (query) => this.api.get('/api/Report/sales', { query }),
  );
  protected readonly abc = load(
    () => (this.tab() === 'abc' ? { ...this.filter(), metric: this.metric() } : undefined),
    (query) => this.api.get('/api/Report/abc', { query }),
  );
  protected readonly inventory = load(
    () => (this.tab() === 'estoque' ? this.stockFilter() : undefined),
    (query) => this.api.get('/api/Report/inventory', { query }),
  );

  protected readonly csv = computed(() => {
    const [path, query] =
      this.tab() === 'vendas'
        ? ['sales', this.filter()]
        : this.tab() === 'abc'
          ? ['abc', { ...this.filter(), metric: this.metric() }]
          : ['inventory', this.stockFilter()];
    return `/api/Report/${path as string}/csv?${new URLSearchParams(cleanQuery(query as object))}`;
  });

  /** Dias e meses chegam como 2026-12-31 e 2026-12. */
  protected name(value: string): string {
    return /^\d{4}-\d{2}(-\d{2})?$/.test(value) ? value.split('-').reverse().join('/') : value;
  }
}

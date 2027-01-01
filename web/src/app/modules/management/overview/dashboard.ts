import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { Access } from '../../../core/access';
import { lastDays, toInputDate, toInstants } from '../../../core/dates';
import { PercentPipe, formatMoney } from '../../../core/format';
import { load } from '../../../core/load';
import { Session } from '../../../core/session';
import { departmentColor, departmentIndex } from '../../../shared/catalog/departments';
import { OtherAppLink } from '../../../shared/other-app-link';
import { CompanySelect } from '../../../shared/stores/company-select';
import { Lookups } from '../../../shared/stores/lookups';
import { UI } from '../../../ui';
import { Bar, Bars } from '../../../ui/bars';
import { Columns } from '../../../ui/columns';
import { Stat } from '../../../ui/stat';
import { ReportsService } from '../reports/reports.service';
import { OpenRegisters } from './open-registers';
import { OverviewService } from './overview.service';
import { todos } from './todo';

const percent = new PercentPipe();
const longDate = new Intl.DateTimeFormat('pt-BR', {
  weekday: 'long',
  day: 'numeric',
  month: 'long',
});

@Component({
  selector: 'app-dashboard',
  imports: [
    OpenRegisters,
    UI,
    Stat,
    Bars,
    Columns,
    CompanySelect,
    RouterLink,
    FormsModule,
    OtherAppLink,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<ui-page-header title="Resumo" [text]="subtitle()">
      <app-company-select label="Loja" empty="Todas as lojas" [(value)]="company" />
      <select aria-label="Período" [ngModel]="days()" (ngModelChange)="days.set($event)">
        @for (d of options; track d) {
          <option [ngValue]="d">Últimos {{ d }} dias</option>
        }
      </select>
    </ui-page-header>
    <ui-load [of]="sales">
      <ui-panel box class="stats">
        <ui-stat big label="Vendido hoje" [value]="today().revenue" [note]="count()" />
        <ui-stat label="Margem de hoje" [value]="today().margin" [note]="today().profit" />
        <ui-stat [label]="'Últimos ' + days() + ' dias'" [value]="total()" [note]="average()" />
        <ui-stat
          label="Estoque a preço de custo"
          [value]="stock()"
          note="Custo líquido do saldo atual"
        />
      </ui-panel>
      <div class="main">
        <ui-panel title="Vendas por dia">
          @if (hasSales()) {
            <ui-columns label="Vendas por dia" [days]="series()" />
          } @else {
            <ui-empty text="Ainda não há vendas neste período.">
              @if (access.can('pdv')) {
                <a uiButton appOtherApp="pdv">Abrir o PDV</a>
              }
            </ui-empty>
          }
        </ui-panel>
        <ui-panel title="Para resolver" class="todo">
          @if (list().length) {
            <ul>
              @for (t of list(); track t.title) {
                <li>
                  <span
                    ><strong>{{ t.title }}</strong
                    ><small class="soft">{{ t.note }}</small></span
                  >
                  @if (t.action; as a) {
                    <a [routerLink]="a.link" [queryParams]="a.query ?? {}">{{ a.label }}</a>
                  }
                </li>
              }
            </ul>
          } @else {
            <p class="soft">{{ loadingTodos() ? 'Carregando…' : 'Nada pendente agora.' }}</p>
          }
        </ui-panel>
      </div>
    </ui-load>
    <div class="two">
      <ui-panel title="Departamentos hoje"
        ><ui-load [of]="departments">
          @if (departmentBars().length) {
            <ui-bars [bars]="departmentBars()" />
          } @else {
            <p class="soft">Nenhuma venda hoje.</p>
          }
        </ui-load></ui-panel
      >
      <ui-panel title="Produtos que mais vendem hoje"
        ><ui-load [of]="products">
          @if (productBars().length) {
            <ui-bars [bars]="productBars()" />
          } @else {
            <p class="soft">Nenhuma venda hoje.</p>
          }
        </ui-load></ui-panel
      >
    </div>
    <ui-panel title="Caixas abertos"><app-open-registers [companyId]="company()" /></ui-panel>`,
  styles: `
    ui-page-header app-company-select,
    ui-page-header select {
      width: auto;
    }
    .stats {
      display: grid;
      grid-template-columns: 1.3fr 1fr 1fr 1fr;
      gap: 16px 24px;
      margin-bottom: 20px;
    }
    .main,
    .two {
      display: grid;
      gap: 20px;
      margin-bottom: 20px;
      align-items: stretch;
    }
    .main {
      grid-template-columns: minmax(0, 2fr) minmax(300px, 1.2fr);
    }
    .two {
      grid-template-columns: repeat(2, minmax(0, 1fr));
    }
    ul {
      margin: 0;
      padding: 0;
      list-style: none;
    }
    li {
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: 12px;
      padding: 10px 0;
      border-top: 1px solid var(--line);
    }
    li span {
      display: grid;
    }
    strong {
      font-weight: 500;
    }
    small {
      font-size: 14px;
    }
    li a {
      display: inline-flex;
      align-items: center;
      min-height: 44px;
      font-weight: 500;
      white-space: nowrap;
    }
    @media (max-width: 1100px) {
      .main,
      .two {
        grid-template-columns: minmax(0, 1fr);
      }
      .stats {
        grid-template-columns: repeat(2, minmax(0, 1fr));
      }
    }
    @media (max-width: 420px) {
      .stats ui-stat[big] {
        grid-column: 1 / -1;
      }
    }
  `,
})
export class Dashboard {
  private readonly reportsService = inject(ReportsService);
  private readonly overviewService = inject(OverviewService);
  protected readonly access = inject(Access);
  protected readonly session = inject(Session);
  protected readonly options = [7, 14, 30];
  protected readonly days = signal(14);
  protected readonly company = signal<number | null>(this.session.current.companyId);
  private readonly categories = inject(Lookups).categories();
  private readonly companies = inject(Lookups).companies();

  private readonly period = computed(() => lastDays(this.days()));
  private readonly filter = computed(() => ({
    From: this.period().from,
    To: this.period().to,
    CompanyId: this.company() ?? undefined,
  }));
  private readonly todayFilter = computed(() => ({
    From: toInputDate(new Date()),
    To: toInputDate(new Date()),
    CompanyId: this.company() ?? undefined,
  }));

  protected readonly sales = load(
    () => this.filter(),
    (f) => this.reportsService.sales({ ...f, groupBy: 'Day' }),
  );
  protected readonly departments = load(
    () => this.todayFilter(),
    (f) => this.reportsService.sales({ ...f, groupBy: 'Department' }),
  );
  protected readonly products = load(
    () => this.todayFilter(),
    (f) => this.reportsService.sales({ ...f, groupBy: 'Product' }),
  );
  private readonly paidToday = load(
    () => ({ company: this.company() }),
    ({ company }) => {
      const { From, To } = toInstants(lastDays(1));
      return this.overviewService.paidSales(company, From, To);
    },
  );
  private readonly inventory = load(
    () => ({ companyId: this.company() ?? undefined, groupBy: 'Company' as const }),
    (query) => this.reportsService.inventory(query),
  );
  // Avisos são por loja; com "Todas as lojas" valem os da loja do operador.
  private readonly alertStore = computed(() => this.company() ?? this.session.current.companyId);
  private readonly below = load(
    () => this.alertStore(),
    (id) => this.overviewService.pricesBelowRecommended(id),
  );
  private readonly empty = load(
    () => this.alertStore(),
    (id) => this.overviewService.outOfStock(id),
  );
  private readonly inbound = load(
    () => this.alertStore(),
    (id) => this.overviewService.inboundProblems(id),
  );
  private readonly blocked = load(
    () => true,
    () => this.overviewService.blockedForSale(),
  );

  private readonly storeName = computed(
    () =>
      this.companies.data()?.find((c) => c.id === this.company())?.name ??
      (this.company() === null ? 'Todas as lojas' : this.session.current.companyName),
  );
  protected readonly subtitle = computed(
    () => `${this.storeName()}, ${longDate.format(new Date()).replace(/ 1 de /, ' 1º de ')}`,
  );
  protected readonly list = computed(() =>
    todos({
      store:
        this.companies.data()?.find((c) => c.id === this.alertStore())?.name ??
        this.session.current.companyName,
      companyId: this.alertStore(),
      below: this.below.data(),
      empty: this.empty.data()?.items,
      blocked: this.blocked.data()?.items,
      inbound: this.inbound.data()?.totalCount,
      can: {
        stock: this.access.can('stock'),
        catalog: this.access.can('catalog'),
        integrations: this.access.can('integrations'),
      },
    }),
  );
  protected readonly loadingTodos = computed(
    () =>
      this.below.loading() ||
      this.empty.loading() ||
      this.blocked.loading() ||
      this.inbound.loading(),
  );

  protected readonly hasSales = computed(() => (this.sales.data()?.rows.length ?? 0) > 0);
  protected readonly series = computed(() => {
    const byDay = new Map((this.sales.data()?.rows ?? []).map((r) => [r.name, r.revenue]));
    const start = new Date(`${this.period().from}T12:00:00`);
    return Array.from({ length: this.days() }, (_, i) => {
      const name = toInputDate(
        new Date(start.getFullYear(), start.getMonth(), start.getDate() + i),
      );
      return { name, value: byDay.get(name) ?? 0 };
    });
  });
  protected readonly today = computed(() => {
    const row = this.sales.data()?.rows.find((r) => r.name === toInputDate(new Date()));
    return {
      revenue: formatMoney(row?.revenue ?? 0),
      margin: percent.transform(row?.marginPercent),
      profit:
        row?.profit != null ? `Lucro de ${formatMoney(row.profit)}` : 'Sem custo para calcular',
    };
  });
  protected readonly count = computed(() => {
    const n = this.paidToday.data()?.totalCount;
    return n === undefined ? '' : `${n} ${n === 1 ? 'venda' : 'vendas'}`;
  });
  protected readonly total = computed(() => formatMoney(this.sales.data()?.total.revenue ?? 0));
  protected readonly average = computed(
    () => `Média de ${formatMoney((this.sales.data()?.total.revenue ?? 0) / this.days())} por dia`,
  );
  protected readonly stock = computed(() => {
    const t = this.inventory.data()?.total;
    return t ? formatMoney(t.netCost) : '…';
  });

  protected readonly departmentBars = computed(() =>
    this.share(this.departments.data()?.rows ?? [], (r) =>
      r.id === null ? undefined : departmentColor(r.id),
    ),
  );
  protected readonly productBars = computed(() => {
    const index = departmentIndex(this.categories.data() ?? []);
    return this.share(this.products.data()?.rows ?? [], (r) => index.get(r.categoryId ?? 0)?.color);
  });

  private share<T extends { name: string; revenue: number; revenuePercent: number | null }>(
    rows: T[],
    color: (row: T) => string | undefined,
  ): Bar[] {
    return rows.slice(0, 5).map((r) => ({
      label: r.name,
      value: r.revenue,
      text: formatMoney(r.revenue),
      note: percent.transform(r.revenuePercent ?? 0),
      share: Math.max(0, r.revenuePercent ?? 0),
      // Sem departamento, cinza: nenhuma cor de departamento.
      color: color(r) ?? 'var(--control)',
    }));
  }
}

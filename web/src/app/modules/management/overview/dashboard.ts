import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ReportsService } from '../reports/reports.service';
import { OverviewService } from './overview.service';
import { lastDays, toInputDate } from '../../../core/dates';
import { formatMoney } from '../../../core/format';
import { load } from '../../../core/load';
import { Access } from '../../../core/access';
import { Session } from '../../../core/session';
import { CompanySelect } from '../../../shared/stores/company-select';
import { UI } from '../../../ui';
import { Bar, Bars } from '../../../ui/bars';
import { Columns } from '../../../ui/columns';
import { Stat } from '../../../ui/stat';
import { OpenRegisters } from './open-registers';

@Component({
  selector: 'app-dashboard',
  imports: [OpenRegisters, UI, Stat, Bars, Columns, CompanySelect, RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<ui-page-header title="Resumo"
      ><app-company-select label="Loja" empty="Todas as lojas" [(value)]="company"
    /></ui-page-header>
    <ui-load [of]="days"
      ><div class="top">
        <div class="today">
          <span>Vendido hoje</span><strong>{{ today() }}</strong>
        </div>
        <div class="stats">
          <ui-stat label="Últimos 30 dias" [value]="month()" [note]="margin()" /><ui-stat
            label="Dinheiro em estoque"
            [value]="stock()"
            note="Custo líquido do saldo atual"
          /><a [routerLink]="access.can('catalog') ? '/catalogo/precos' : null"
            ><ui-stat
              label="Preços abaixo do recomendado"
              [value]="below()"
              [note]="access.can('catalog') ? 'Ver e corrigir' : undefined"
          /></a>
        </div>
      </div>
      <div class="main">
        <ui-panel title="Faturamento por dia">
          @if (hasSales()) {
            <ui-columns label="Faturamento por dia" [days]="series()" />
          } @else {
            <ui-empty text="Ainda não há vendas neste período.">
              @if (access.can('pdv')) {
                <a uiButton routerLink="/pdv">Abrir o PDV</a>
              }
            </ui-empty>
          }
        </ui-panel>
        <ui-panel title="Caixas abertos"
          ><app-open-registers [companyId]="company()"
        /></ui-panel></div
    ></ui-load>
    @if (hasSales()) {
      <div class="two">
        <ui-panel title="Departamentos"
          ><ui-load [of]="departments"
            ><ui-bars [bars]="share(departments.data()?.rows ?? [])" /></ui-load
        ></ui-panel>
        <ui-panel title="Produtos que mais faturam"
          ><ui-load [of]="products"><ui-bars [bars]="share(products.data()?.rows ?? [])" /></ui-load
        ></ui-panel>
      </div>
    }`,
  styles: `
    .top,
    .main,
    .two {
      display: grid;
      gap: 20px;
      margin-bottom: 20px;
    }
    .top {
      grid-template-columns: minmax(300px, 1fr) 2fr;
    }
    .main {
      grid-template-columns: 2fr minmax(280px, 1fr);
    }
    .two {
      grid-template-columns: 1fr 1fr;
    }
    .today {
      display: grid;
      align-content: center;
      padding: 20px 28px 20px 76px;
      background: var(--tag);
      clip-path: polygon(48px 0, 100% 0, 100% 100%, 48px 100%, 0 50%);
    }
    .today span {
      font-weight: 600;
    }
    .today strong {
      font: 700 clamp(40px, 4.2vw, 60px)/1 var(--display);
      white-space: nowrap;
    }
    .stats {
      display: grid;
      grid-template-columns: repeat(3, 1fr);
      gap: 24px;
      padding: 20px 24px;
      background: var(--paper);
      border-radius: 4px;
    }
    .stats a {
      text-decoration: none;
    }
    @media (max-width: 1080px) {
      .top,
      .main,
      .two {
        grid-template-columns: 1fr;
      }
    }
    @media (max-width: 600px) {
      .stats {
        grid-template-columns: 1fr;
      }
    }
  `,
})
export class Dashboard {
  private readonly reportsService = inject(ReportsService);
  private readonly overviewService = inject(OverviewService);
  protected readonly access = inject(Access);
  protected readonly session = inject(Session);
  protected readonly company = signal<number | null>(this.session.current.companyId);
  private readonly period = lastDays(30);
  private readonly filter = computed(() => ({
    From: this.period.from,
    To: this.period.to,
    CompanyId: this.company() ?? undefined,
  }));
  protected readonly days = load(
    () => this.filter(),
    (f) => this.reportsService.sales({ ...f, groupBy: 'Day' }),
  );
  protected readonly departments = load(
    () => this.filter(),
    (f) => this.reportsService.sales({ ...f, groupBy: 'Department' }),
  );
  protected readonly products = load(
    () => this.filter(),
    (f) => this.reportsService.sales({ ...f, groupBy: 'Product' }),
  );
  private readonly inventory = load(
    () => ({ companyId: this.company() ?? undefined, groupBy: 'Company' as const }),
    (query) => this.reportsService.inventory(query),
  );
  private readonly pricing = load(
    () => true,
    () => this.overviewService.pricesBelowRecommended(this.session.current.companyId),
  );

  protected readonly hasSales = computed(() => (this.days.data()?.rows.length ?? 0) > 0);
  protected readonly series = computed(() => {
    const byDay = new Map((this.days.data()?.rows ?? []).map((r) => [r.name, r.revenue]));
    const start = new Date(`${this.period.from}T12:00:00`);
    return Array.from({ length: 30 }, (_, i) => {
      const name = toInputDate(
        new Date(start.getFullYear(), start.getMonth(), start.getDate() + i),
      );
      return { name, value: byDay.get(name) ?? 0 };
    });
  });
  protected readonly today = computed(() => formatMoney(this.series().at(-1)!.value));
  protected readonly month = computed(() => formatMoney(this.days.data()?.total.revenue ?? 0));
  protected readonly margin = computed(() => {
    const total = this.days.data()?.total;
    return total?.marginPercent != null
      ? `Margem de ${String(total.marginPercent).replace('.', ',')}%`
      : 'Margem sem custo para calcular';
  });
  protected readonly stock = computed(() => {
    const t = this.inventory.data()?.total;
    return t ? formatMoney(t.netCost) : '…';
  });
  protected readonly below = computed(() => String(this.pricing.data()?.totalCount ?? '…'));

  protected share(rows: { name: string; revenue: number; revenuePercent: number | null }[]): Bar[] {
    return rows.slice(0, 6).map((r) => ({
      label: r.name,
      value: r.revenue,
      text: formatMoney(r.revenue),
      note: `${String(r.revenuePercent ?? 0).replace('.', ',')}% das vendas`,
    }));
  }
}

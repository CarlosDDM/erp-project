import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Api } from '../core/api/api';
import { lastDays, toInputDate } from '../core/dates';
import { formatMoney } from '../core/format';
import { load } from '../core/load';
import { Session } from '../core/session';
import { CompanySelect } from '../shared/company-select';
import { UI } from '../ui';
import { Bar, Bars } from '../ui/bars';
import { Columns } from '../ui/columns';
import { Stat } from '../ui/stat';

@Component({
  selector: 'app-home',
  imports: [UI, Stat, Bars, Columns, CompanySelect, RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<ui-page-header title="Resumo dos últimos 30 dias"
      ><app-company-select label="Loja" empty="Todas as lojas" [(value)]="company"
    /></ui-page-header>
    <ui-load [of]="days"
      ><div class="stats">
        <ui-stat label="Vendido hoje" [value]="today()" /><ui-stat
          label="Vendido em 30 dias"
          [value]="month()"
          [note]="margin()"
        />
        <ui-stat
          label="Dinheiro em estoque"
          [value]="stock()"
          note="Custo líquido do saldo atual"
        /><ui-stat
          label="Preços abaixo do recomendado"
          [value]="below()"
          [note]="'Em ' + session.current.companyName"
        />
      </div>
      <section>
        <h2>Faturamento por dia</h2>
        @if (hasSales()) {
          <ui-columns label="Faturamento por dia" [days]="series()" />
        } @else {
          <ui-empty text="Ainda não há vendas neste período."
            ><a uiButton routerLink="/pdv">Abrir o PDV</a></ui-empty
          >
        }
      </section></ui-load
    >
    @if (hasSales()) {
      <div class="two">
        <section>
          <h2>Departamentos</h2>
          <ui-load [of]="departments"
            ><ui-bars [bars]="share(departments.data()?.rows ?? [])"
          /></ui-load>
        </section>
        <section>
          <h2>Produtos que mais faturam</h2>
          <ui-load [of]="products"><ui-bars [bars]="share(products.data()?.rows ?? [])" /></ui-load>
        </section>
      </div>
    }`,
  styles: `
    .stats {
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(190px, 1fr));
      gap: 24px;
    }
    section {
      margin-top: 36px;
    }
    h2 {
      margin-bottom: 14px;
    }
    .two {
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(min(100%, 340px), 1fr));
      gap: 0 48px;
    }
  `,
})
export class Home {
  private readonly api = inject(Api);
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
    (f) => this.api.get('/api/Report/sales', { query: { ...f, groupBy: 'Day' } }),
  );
  protected readonly departments = load(
    () => this.filter(),
    (f) => this.api.get('/api/Report/sales', { query: { ...f, groupBy: 'Department' } }),
  );
  protected readonly products = load(
    () => this.filter(),
    (f) => this.api.get('/api/Report/sales', { query: { ...f, groupBy: 'Product' } }),
  );
  private readonly inventory = load(
    () => ({ companyId: this.company() ?? undefined, groupBy: 'Company' as const }),
    (query) => this.api.get('/api/Report/inventory', { query }),
  );
  private readonly pricing = load(
    () => true,
    () =>
      this.api.get('/api/Pricing', {
        query: {
          CompanyId: this.session.current.companyId,
          OnlyBelowRecommended: true,
          PageSize: 1,
        },
      }),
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
    return rows
      .slice(0, 6)
      .map((r) => ({
        label: r.name,
        value: r.revenue,
        text: formatMoney(r.revenue),
        note: `${String(r.revenuePercent ?? 0).replace('.', ',')}% das vendas`,
      }));
  }
}

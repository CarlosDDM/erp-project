import { ChangeDetectionStrategy, Component, computed, inject, input, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { FORMATS } from '@erp/comum/core/format';
import { load } from '@erp/comum/core/load';
import { UI } from '@erp/comum/ui';
import { ReportFilter, SALES_GROUPS, SalesGroup, rowName, salesQuery } from './report-filter';
import { ReportsService } from './reports.service';

@Component({
  selector: 'app-sales-report',
  imports: [UI, FORMATS, FormsModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<ui-filters
      ><ui-field label="Agrupar por" class="labeled"
        ><select [(ngModel)]="group">
          @for (g of groups; track g) {
            <option [ngValue]="g">{{ g | label }}</option>
          }
        </select></ui-field
      ><a uiButton kind="secondary" [href]="csv()" download>Baixar para o Excel</a></ui-filters
    >
    <ui-load [of]="report">
      @if (report.data(); as r) {
        @if (r.rows.length) {
          <div class="box">
            <table class="list">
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
                    <th class="m-title">{{ name(l.name) }}</th>
                    <td class="num" data-label="Quantidade">{{ l.quantity | qty }}</td>
                    <td class="num" data-label="% da quantidade">{{ l.quantityPercent | pct }}</td>
                    <td class="num m-value">{{ l.revenue | money }}</td>
                    <td class="num" data-label="% do faturamento">{{ l.revenuePercent | pct }}</td>
                    <td class="num" data-label="Custo líquido">{{ l.netCost | money }}</td>
                    <td class="num" data-label="Lucro" [class.bad]="(l.profit ?? 0) < 0">
                      {{ l.profit | money }}
                    </td>
                    <td class="num" data-label="Margem">{{ l.marginPercent | pct }}</td>
                    <td class="num" data-label="Markup">{{ l.markupPercent | pct }}</td>
                  </tr>
                }
                <tr class="total">
                  <th class="m-title">Total</th>
                  <td class="num" data-label="Quantidade">{{ r.total.quantity | qty }}</td>
                  <td class="m-hide"></td>
                  <td class="num m-value" data-testid="faturamento">
                    {{ r.total.revenue | money }}
                  </td>
                  <td class="m-hide"></td>
                  <td class="num" data-label="Custo líquido">{{ r.total.netCost | money }}</td>
                  <td class="num" data-label="Lucro">{{ r.total.profit | money }}</td>
                  <td class="num" data-label="Margem">{{ r.total.marginPercent | pct }}</td>
                  <td class="num" data-label="Markup">{{ r.total.markupPercent | pct }}</td>
                </tr>
              </tbody>
            </table>
          </div>
          @if (r.total.revenueWithoutCost) {
            <p class="soft note">
              {{ r.total.revenueWithoutCost | money }} vendidos sem custo conhecido ficaram fora do
              lucro, da margem e do markup.
            </p>
          }
        } @else {
          <ui-empty text="Nenhuma venda com esses filtros." />
        }
      }
    </ui-load>`,
  styles: '.note { margin-top: 12px; }',
})
export class SalesReport {
  readonly filter = input.required<ReportFilter>();
  private readonly reportsService = inject(ReportsService);
  protected readonly groups: SalesGroup[] = [...SALES_GROUPS, 'Day', 'Month'];
  protected readonly group = signal<SalesGroup>('Product');
  private readonly query = computed(() => salesQuery(this.filter(), this.group()));
  protected readonly report = load(
    () => this.query(),
    (query) => this.reportsService.sales(query),
  );
  protected readonly csv = computed(() => this.reportsService.csvUrl('sales', this.query()));
  protected readonly name = rowName;
}

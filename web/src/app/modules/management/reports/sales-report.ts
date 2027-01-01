import { ChangeDetectionStrategy, Component, computed, inject, input, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { FORMATS } from '../../../core/format';
import { load } from '../../../core/load';
import { UI } from '../../../ui';
import { ReportFilter, SALES_GROUPS, SalesGroup, rowName, salesQuery } from './report-filter';
import { ReportsService } from './reports.service';

@Component({
  selector: 'app-sales-report',
  imports: [UI, FORMATS, FormsModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<ui-panel
    ><ui-filters
      ><ui-field label="Agrupar por"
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
                    <td class="num" [class.bad]="(l.profit ?? 0) < 0">{{ l.profit | money }}</td>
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
              {{ r.total.revenueWithoutCost | money }} vendidos sem custo conhecido ficaram fora do
              lucro, da margem e do markup.
            </p>
          }
        } @else {
          <ui-empty text="Nenhuma venda com esses filtros." />
        }
      }</ui-load
  ></ui-panel>`,
  styles:
    '.note { margin-top: 12px; } .share { position: relative; } .share i { position: absolute; left: 0; bottom: 4px; height: 5px; max-width: calc(100% - 12px); background: var(--tag); }',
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

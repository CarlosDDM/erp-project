import { ChangeDetectionStrategy, Component, computed, inject, input, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import type { Schema } from '../../../core/api/api';
import { FORMATS } from '../../../core/format';
import { load } from '../../../core/load';
import { UI } from '../../../ui';
import { Stat } from '../../../ui/stat';
import type { ReportFilter } from './report-filter';
import { ReportsService } from './reports.service';

@Component({
  selector: 'app-inventory-report',
  imports: [UI, FORMATS, FormsModule, Stat],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<ui-panel
    ><ui-filters
      ><ui-field label="Agrupar por"
        ><select [(ngModel)]="group">
          @for (g of groups; track g) {
            <option [ngValue]="g">{{ g | label }}</option>
          }
        </select></ui-field
      ><ui-field label="Juros ao mês (%)"
        ><ui-number [decimals]="2" testId="juros" [(value)]="rate" /></ui-field
      ><a uiButton kind="secondary" [href]="csv()" download>Baixar para o Excel</a></ui-filters
    >
    <ui-load [of]="report">
      @if (report.data(); as r) {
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
      }</ui-load
  ></ui-panel>`,
  styles:
    '.stats { display: grid; grid-template-columns: repeat(auto-fit, minmax(180px, 1fr)); gap: 24px; margin-bottom: 24px; } .note { margin-top: 12px; }',
})
export class InventoryReport {
  readonly filter = input.required<ReportFilter>();
  private readonly reportsService = inject(ReportsService);
  protected readonly groups: Schema['InventoryGroupBy'][] = [
    'Department',
    'Section',
    'Category',
    'Product',
    'Brand',
    'Company',
  ];
  protected readonly group = signal<Schema['InventoryGroupBy']>('Department');
  protected readonly rate = signal<number | null>(null);
  private readonly query = computed(() => ({
    companyId: this.filter().companyId ?? undefined,
    categoryId: this.filter().categoryId ?? undefined,
    monthlyRatePercent: this.rate() ?? undefined,
    groupBy: this.group(),
  }));
  protected readonly report = load(
    () => this.query(),
    (query) => this.reportsService.inventory(query),
  );
  protected readonly csv = computed(() => this.reportsService.csvUrl('inventory', this.query()));
}

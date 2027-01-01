import { ChangeDetectionStrategy, Component, computed, inject, input, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import type { Schema } from '../../../core/api/api';
import { FORMATS } from '../../../core/format';
import { load } from '../../../core/load';
import { UI } from '../../../ui';
import { Stat } from '../../../ui/stat';
import { ReportFilter, SALES_GROUPS, SalesGroup, salesQuery } from './report-filter';
import { ReportsService } from './reports.service';

@Component({
  selector: 'app-abc-report',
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
      ><ui-field label="Classificar por"
        ><select [(ngModel)]="metric">
          @for (m of metrics; track m) {
            <option [ngValue]="m">{{ m | label }}</option>
          }
        </select></ui-field
      ><a uiButton kind="secondary" [href]="csv()" download>Baixar para o Excel</a></ui-filters
    >
    <ui-load [of]="report">
      @if (report.data(); as r) {
        @if (r.rows.length) {
          <div class="stats">
            @for (c of r.classes; track c.class) {
              <ui-stat
                [label]="'Classe ' + c.class"
                [value]="c.items + (c.items === 1 ? ' item' : ' itens')"
                [note]="(c.percent ?? 0 | pct) + ' do total'"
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
                    <td>
                      <b class="class" [class.a]="l.class === 'A'">{{ l.class ?? 'Sem custo' }}</b>
                    </td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
        } @else {
          <ui-empty text="Nenhuma venda com esses filtros." />
        }
      }</ui-load
  ></ui-panel>`,
  styles:
    '.stats { display: grid; grid-template-columns: repeat(auto-fit, minmax(160px, 1fr)); gap: 24px; margin-bottom: 24px; } .class { display: inline-block; min-width: 30px; padding: 1px 8px; text-align: center; } .a { background: var(--tag); }',
})
export class AbcReport {
  readonly filter = input.required<ReportFilter>();
  private readonly reportsService = inject(ReportsService);
  protected readonly groups = SALES_GROUPS;
  protected readonly metrics: Schema['AbcMetric'][] = ['Revenue', 'Profit', 'Quantity'];
  protected readonly group = signal<SalesGroup>('Product');
  protected readonly metric = signal<Schema['AbcMetric']>('Revenue');
  private readonly query = computed(() => ({
    ...salesQuery(this.filter(), this.group()),
    metric: this.metric(),
  }));
  protected readonly report = load(
    () => this.query(),
    (query) => this.reportsService.abc(query),
  );
  protected readonly csv = computed(() => this.reportsService.csvUrl('abc', this.query()));
}

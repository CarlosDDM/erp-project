import { ChangeDetectionStrategy, Component, computed, inject, input, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import type { Schema } from '../../../core/api/api';
import { FORMATS } from '../../../core/format';
import { load } from '../../../core/load';
import { UI } from '../../../ui';
import { ReportFilter, SALES_GROUPS, SalesGroup, salesQuery } from './report-filter';
import { ReportsService } from './reports.service';

@Component({
  selector: 'app-abc-report',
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
          <div class="curve">
            @for (c of r.classes; track c.class) {
              @if (c.items) {
                <div [class]="'k' + c.class" [style.flex-grow]="c.percent || 1">
                  <strong>{{ c.class }}</strong><span
                    >{{ c.items }} {{ c.items === 1 ? 'item' : 'itens' }}</span
                  ><span>{{ c.percent | pct }} do total</span>
                </div>
              }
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
                      <b [class]="'class' + (l.class ? ' k' + l.class : '')">{{
                        l.class ?? 'Sem custo'
                      }}</b>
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
  styles: `
    .curve {
      display: flex;
      gap: 3px;
      margin-bottom: 24px;
    }
    .curve div {
      display: grid;
      flex-basis: 110px;
      padding: 12px 14px;
      line-height: 1.3;
    }
    .curve strong {
      font: 700 44px/1 var(--display);
    }
    .kA {
      background: var(--tag);
    }
    .kB {
      background: #c9d3ff;
    }
    .kC {
      background: var(--shelf);
    }
    .class {
      display: inline-block;
      min-width: 30px;
      padding: 1px 8px;
      text-align: center;
    }
    @media (max-width: 600px) {
      .curve {
        flex-direction: column;
      }
      .curve div {
        grid-template-columns: 44px 1fr auto;
        align-items: center;
        flex-basis: auto;
        padding-block: 8px;
      }
      .curve strong {
        font-size: 30px;
      }
    }
  `,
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

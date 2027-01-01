import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { formatMoney } from '../core/format';

/** Faturamento por dia, em colunas. Cada coluna diz o dia e o valor ao passar o mouse ou receber foco. */
@Component({
  selector: 'ui-columns',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<div class="plot" role="list" [attr.aria-label]="label()">
      @for (d of columns(); track d.name) {
        <div class="col" role="listitem" tabindex="0" [attr.aria-label]="d.text">
          <i [style.height.%]="d.height"></i><span>{{ d.text }}</span>
        </div>
      }
    </div>
    <div class="axis">
      <span>{{ columns().at(0)?.day }}</span
      ><span>{{ columns().at(-1)?.day }}</span>
    </div>`,
  styles: `
    .plot {
      position: relative;
      display: flex;
      align-items: flex-end;
      gap: 2px;
      height: 180px;
      border-bottom: 2px solid var(--ink);
    }
    .col {
      flex: 1;
      display: flex;
      align-items: flex-end;
      height: 100%;
    }
    i {
      width: 100%;
      max-width: 40px;
      margin: auto auto 0;
      background: var(--ink);
    }
    .col:hover i,
    .col:focus i {
      background: var(--red);
    }
    .col span {
      position: absolute;
      top: 0;
      right: 0;
      visibility: hidden;
      padding: 2px 8px;
      background: #fff;
      font-weight: 600;
    }
    .col:hover span,
    .col:focus span {
      visibility: visible;
    }
    .axis {
      display: flex;
      justify-content: space-between;
      margin-top: 4px;
      font-size: 14px;
      color: var(--soft);
    }
  `,
})
export class Columns {
  readonly label = input.required<string>();
  /** Dias no formato AAAA-MM-DD. */
  readonly days = input.required<{ name: string; value: number }[]>();
  protected readonly columns = computed(() => {
    const max = Math.max(1, ...this.days().map((d) => d.value));
    return this.days().map((d) => {
      const day = d.name.split('-').reverse().slice(0, 2).join('/');
      return {
        name: d.name,
        day,
        text: `${day}: ${formatMoney(d.value)}`,
        height: Math.max(0, (d.value / max) * 100),
      };
    });
  });
}

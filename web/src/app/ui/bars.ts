import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';

export interface Bar {
  label: string;
  value: number;
  text: string;
  note?: string;
}

/** Comparação em barras horizontais, com o valor escrito em cada linha. */
@Component({
  selector: 'ui-bars',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<ul>
    @for (b of bars(); track $index) {
      <li>
        <div class="top">
          <span>{{ b.label }}</span
          ><b>{{ b.text }}</b>
        </div>
        <div class="track"><div [style.width.%]="width(b)"></div></div>
        @if (b.note) {
          <small>{{ b.note }}</small>
        }
      </li>
    }
  </ul>`,
  styles: `
    ul {
      display: grid;
      gap: 14px;
      margin: 0;
      padding: 0;
      list-style: none;
    }
    .top {
      display: flex;
      justify-content: space-between;
      gap: 16px;
    }
    .track {
      height: 12px;
      background: var(--shelf);
    }
    .track div {
      height: 100%;
      background: var(--ink);
    }
    small {
      font-size: 14px;
      color: var(--soft);
    }
  `,
})
export class Bars {
  readonly bars = input.required<Bar[]>();
  private readonly max = computed(() => Math.max(0, ...this.bars().map((b) => b.value)));
  protected width(bar: Bar): number {
    return this.max() > 0 ? Math.max(0, (bar.value / this.max()) * 100) : 0;
  }
}

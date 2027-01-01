import { ChangeDetectionStrategy, Component, input } from '@angular/core';

export interface Bar {
  label: string;
  value: number;
  text: string;
  note?: string;
  color?: string;
  /** Participação no total, em %: é a largura da barra. */
  share: number;
}

/** Comparação em barras horizontais, com o nome e o valor escritos em cada linha. */
@Component({
  selector: 'ui-bars',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<ul>
    @for (b of bars(); track $index) {
      <li>
        <div class="top">
          <span>{{ b.label }}</span><b>{{ b.text }}</b>
          @if (b.note) {
            <small>{{ b.note }}</small>
          }
        </div>
        <div class="track" aria-hidden="true">
          <div [style.width.%]="b.share" [style.background]="b.color"></div>
        </div>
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
      align-items: baseline;
      gap: 12px;
      margin-bottom: 6px;
    }
    span {
      flex: 1;
    }
    b {
      font-weight: 600;
      white-space: nowrap;
    }
    small {
      min-width: 48px;
      color: var(--soft);
      font-size: 15px;
      text-align: right;
    }
    .track {
      height: 6px;
      border-radius: 3px;
      background: var(--neutral);
    }
    .track div {
      height: 100%;
      border-radius: 3px;
      background: var(--action);
    }
  `,
})
export class Bars {
  readonly bars = input.required<Bar[]>();
}

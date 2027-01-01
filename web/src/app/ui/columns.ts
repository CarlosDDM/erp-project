import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { formatMoney } from '../core/format';
import { toInputDate } from '../core/dates';

const whole = new Intl.NumberFormat('pt-BR', { maximumFractionDigits: 0 });

/**
 * Faturamento por dia, com o valor escrito em cada coluna. Em espaço estreito as colunas viram linhas,
 * para os valores não se sobreporem. Com muitos dias os valores aparecem ao passar o mouse ou focar.
 */
@Component({
  selector: 'ui-columns',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<div
      class="plot"
      role="list"
      [attr.aria-label]="label()"
      [class.many]="days().length > 16"
      [class.sparse]="sparse()"
    >
      @for (d of columns(); track d.name) {
        <div
          class="col"
          role="listitem"
          tabindex="0"
          [class.today]="d.today"
          [class.none]="!d.value"
          [attr.aria-label]="d.text"
          [style.--size]="d.height + '%'"
        >
          <span class="value" aria-hidden="true">{{ d.short }}</span>
          <i aria-hidden="true"></i>
          <span class="day" aria-hidden="true">{{ d.day }}</span>
        </div>
      }
    </div>
    @if (sparse()) {
      <p class="note">Aparecem só os dias com venda e o de hoje.</p>
    }`,
  styles: `
    :host {
      display: block;
      container-type: inline-size;
    }
    .note {
      display: none;
      margin-top: 8px;
      font-size: 13px;
      color: var(--soft);
    }
    .plot {
      display: flex;
      align-items: stretch;
      gap: 6px;
      height: 250px;
    }
    .col {
      position: relative;
      display: flex;
      flex: 1;
      flex-direction: column;
      justify-content: flex-end;
      align-items: center;
    }
    .col:focus-visible {
      outline-offset: 0;
    }
    i {
      width: 100%;
      max-width: 44px;
      height: calc(var(--size) * 0.82);
      min-height: 2px;
      border-radius: 3px 3px 0 0;
      background: #b9c4e8;
    }
    .value {
      font-size: 12px;
      color: var(--soft);
      white-space: nowrap;
    }
    .day {
      margin-top: 6px;
      font-size: 13px;
      color: var(--soft);
    }
    .today i,
    .col:hover i,
    .col:focus i {
      background: var(--action);
    }
    .today .value,
    .today .day {
      color: var(--ink);
      font-weight: 600;
    }
    .many .value {
      position: absolute;
      top: 0;
      visibility: hidden;
    }
    .many .col:hover .value,
    .many .col:focus .value {
      visibility: visible;
      z-index: 1;
      padding: 0 4px;
      background: var(--surface);
    }
    .many .day {
      font-size: 11px;
    }
    @container (max-width: 520px) {
      .plot {
        flex-direction: column;
        gap: 4px;
        height: auto;
      }
      .col {
        flex-direction: row;
        justify-content: flex-start;
        gap: 8px;
        min-height: 22px;
      }
      .day {
        order: -1;
        width: 38px;
        margin: 0;
        text-align: right;
      }
      i {
        width: calc(var(--size) * 0.68);
        max-width: none;
        height: 12px;
        min-width: 2px;
        border-radius: 0 3px 3px 0;
      }
      .value {
        order: 1;
      }
      .many .value {
        position: static;
        visibility: visible;
      }
      /* Em linhas, um mês quase sem venda seria uma tela de traços vazios. */
      .sparse .col.none:not(.today) {
        display: none;
      }
      .note {
        display: block;
      }
    }
  `,
})
export class Columns {
  readonly label = input.required<string>();
  /** Dias no formato AAAA-MM-DD. */
  readonly days = input.required<{ name: string; value: number }[]>();
  /** A maioria dos dias sem venda. */
  protected readonly sparse = computed(
    () => this.days().filter((d) => !d.value).length > this.days().length / 2,
  );
  protected readonly columns = computed(() => {
    const max = Math.max(1, ...this.days().map((d) => d.value));
    const now = toInputDate(new Date());
    return this.days().map((d) => {
      const today = d.name === now;
      return {
        name: d.name,
        value: d.value,
        today,
        day: today ? 'hoje' : d.name.slice(8),
        // Dia sem venda fica só com o traço: uma fileira de zeros não informa nada.
        short: d.value ? whole.format(d.value) : '',
        text: `${d.name.split('-').reverse().slice(0, 2).join('/')}: ${formatMoney(d.value)}`,
        height: Math.max(0, (d.value / max) * 100),
      };
    });
  });
}

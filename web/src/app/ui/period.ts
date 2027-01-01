import { ChangeDetectionStrategy, Component, computed, linkedSignal, model } from '@angular/core';
import { Period, lastDays, toInputDate } from '../core/dates';

const options: { id: string; label: string; period: () => Period }[] = [
  { id: 'hoje', label: 'Hoje', period: () => lastDays(1) },
  { id: '7', label: 'Últimos 7 dias', period: () => lastDays(7) },
  { id: '14', label: 'Últimos 14 dias', period: () => lastDays(14) },
  { id: '30', label: 'Últimos 30 dias', period: () => lastDays(30) },
  {
    id: 'mes',
    label: 'Este mês',
    period: () => ({
      from: toInputDate(new Date()).slice(0, 8) + '01',
      to: toInputDate(new Date()),
    }),
  },
];

/** Período em um seletor; "Escolher datas" mostra De e Até. */
@Component({
  selector: 'ui-period',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<select aria-label="Período" (change)="choose($event)">
      @for (o of options; track o.id) {
        <option [value]="o.id" [selected]="o.id === choice()">{{ o.label }}</option>
      }
      <option value="datas" [selected]="choice() === 'datas'">Escolher datas</option>
    </select>
    @if (choice() === 'datas') {
      <label
        >De
        <input type="date" [max]="value().to" [value]="value().from" (change)="set('from', $event)"
      /></label>
      <label
        >Até
        <input type="date" [min]="value().from" [value]="value().to" (change)="set('to', $event)"
      /></label>
    }`,
  styles: `
    :host {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      gap: 10px;
    }
    select {
      width: auto;
      font-weight: 500;
      border-color: var(--edge);
    }
    label {
      display: flex;
      align-items: center;
      gap: 6px;
      color: var(--soft);
    }
    input:not(#_) {
      width: auto;
    }
  `,
})
export class PeriodFilter {
  readonly value = model.required<Period>();
  protected readonly options = options;
  private readonly matching = computed(() => {
    const { from, to } = this.value();
    return options.find((o) => o.period().from === from && o.period().to === to)?.id ?? 'datas';
  });
  // "Escolher datas" continua escolhido mesmo que as datas coincidam com uma opção pronta.
  protected readonly choice = linkedSignal<string, string>({
    source: this.matching,
    computation: (match, previous) => (previous?.value === 'datas' ? 'datas' : match),
  });

  protected choose(event: Event): void {
    const id = (event.target as HTMLSelectElement).value;
    this.choice.set(id);
    const option = options.find((o) => o.id === id);
    if (option) this.value.set(option.period());
  }

  protected set(key: keyof Period, event: Event): void {
    this.value.set({ ...this.value(), [key]: (event.target as HTMLInputElement).value });
  }
}

import { ChangeDetectionStrategy, Component, model } from '@angular/core';
import { Period, lastDays, toInputDate } from '../core/dates';
import { Button } from './button';
import { Field } from './field';

@Component({
  selector: 'ui-period',
  imports: [Button, Field],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: ` <ui-field label="De"
      ><input type="date" [max]="value().to" [value]="value().from" (change)="set('from', $event)"
    /></ui-field>
    <ui-field label="Até"
      ><input type="date" [min]="value().from" [value]="value().to" (change)="set('to', $event)"
    /></ui-field>
    <div>
      @for (o of options; track o.label) {
        <button uiButton kind="quiet" type="button" (click)="value.set(o.period())">
          {{ o.label }}
        </button>
      }
    </div>`,
  styles: `
    :host {
      display: flex;
      flex-wrap: wrap;
      align-items: flex-end;
      gap: 12px;
    }
    div {
      display: flex;
    }
  `,
})
export class PeriodFilter {
  readonly value = model.required<Period>();
  protected readonly options = [
    { label: 'Hoje', period: () => lastDays(1) },
    { label: '7 dias', period: () => lastDays(7) },
    { label: '30 dias', period: () => lastDays(30) },
    {
      label: 'Este mês',
      period: () => ({
        from: toInputDate(new Date()).slice(0, 8) + '01',
        to: toInputDate(new Date()),
      }),
    },
  ];

  protected set(key: keyof Period, event: Event): void {
    this.value.set({ ...this.value(), [key]: (event.target as HTMLInputElement).value });
  }
}

import { ChangeDetectionStrategy, Component, input, output, signal } from '@angular/core';
import { UI } from '@erp/comum/ui';

/** Peso ou volume de um produto que não é vendido por unidade. */
@Component({
  selector: 'app-weight-form',
  imports: [UI],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<form
    class="stack"
    (submit)="$event.preventDefault(); amount()! > 0 && confirmed.emit(amount()!)"
  >
    <ui-field [label]="type() === 'Kg' ? 'Peso em quilos' : 'Volume em litros'"
      ><ui-number testId="peso" [(value)]="amount"
    /></ui-field>
    <button uiButton [disabled]="!(amount()! > 0)">Adicionar à venda</button>
  </form>`,
})
export class WeightForm {
  readonly type = input.required<string>();
  readonly confirmed = output<number>();
  protected readonly amount = signal<number | null>(null);
}

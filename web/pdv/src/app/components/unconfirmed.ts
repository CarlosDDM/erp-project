import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { UI } from '@erp/comum/ui';

/** Uma gravação sem confirmação: nada é repetido antes de conferir. */
@Component({
  selector: 'app-unconfirmed',
  imports: [UI],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<div role="alert">
    <p>
      <strong>Não foi possível confirmar</strong> se a última operação foi gravada. Não cobre nem
      repita antes de conferir.
    </p>
    <button uiButton type="button" [busy]="busy()" (click)="check.emit()">Conferir de novo</button>
  </div>`,
  styles: `
    :host {
      display: block;
    }
    div {
      display: grid;
      gap: 10px;
      padding: 12px;
      border: 1px solid var(--red);
      border-radius: 8px;
      background: var(--red-tint);
    }
  `,
})
export class Unconfirmed {
  readonly busy = input(false);
  readonly check = output<void>();
}

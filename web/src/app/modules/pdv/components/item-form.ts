import {
  ChangeDetectionStrategy,
  Component,
  computed,
  input,
  linkedSignal,
  output,
} from '@angular/core';
import { UI } from '../../../ui';
import type { OrderItem } from '../services/sale.store';

@Component({
  selector: 'app-item-form',
  imports: [UI],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<form
    class="stack"
    (submit)="
      $event.preventDefault();
      valid() && saved.emit({ quantity: quantity()!, discount: discount() ?? 0 })
    "
  >
    <ui-field label="Quantidade"
      ><div class="step">
        <button
          uiButton
          kind="secondary"
          type="button"
          aria-label="Diminuir"
          [disabled]="!((quantity() ?? 0) > 1)"
          (click)="quantity.set(quantity()! - 1)"
        >
          <ui-icon name="remove" />
        </button>
        <ui-number testId="quantidade" [(value)]="quantity" /><button
          uiButton
          kind="secondary"
          type="button"
          aria-label="Aumentar"
          (click)="quantity.set((quantity() ?? 0) + 1)"
        >
          <ui-icon name="add" />
        </button></div
    ></ui-field>
    <ui-field label="Desconto no item"><ui-money testId="desconto" [(value)]="discount" /></ui-field
    ><button uiButton [disabled]="!valid()">Salvar item</button>
  </form>`,
  styles: '.step { display: grid; grid-template-columns: auto 1fr auto; gap: 8px; }',
})
export class ItemForm {
  readonly item = input.required<OrderItem>();
  readonly saved = output<{ quantity: number; discount: number }>();
  protected readonly quantity = linkedSignal<number | null>(() => this.item().quantity);
  protected readonly discount = linkedSignal<number | null>(() => this.item().discount || null);
  protected readonly valid = computed(() => (this.quantity() ?? 0) > 0);
}

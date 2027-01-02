import { ChangeDetectionStrategy, Component, computed, input, model } from '@angular/core';

const format = new Intl.NumberFormat('pt-BR', { minimumFractionDigits: 2 });

/** Digita como na maquininha: os números entram pelos centavos. */
@Component({
  selector: 'ui-money',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<input
    inputmode="numeric"
    autocomplete="off"
    [attr.aria-label]="label()"
    [attr.data-testid]="testId()"
    [value]="text()"
    [disabled]="disabled()"
    placeholder="0,00"
    (input)="type($event)"
    (focus)="select($event)"
  />`,
  styles: `
    :host {
      display: block;
    }
    input {
      text-align: right;
    }
  `,
})
export class MoneyInput {
  readonly value = model<number | null>(null);
  readonly label = input<string>();
  readonly testId = input<string>();
  readonly disabled = input(false);
  protected readonly text = computed(() =>
    this.value() == null ? '' : format.format(this.value()!),
  );

  protected type(event: Event): void {
    const field = event.target as HTMLInputElement;
    const digits = field.value.replace(/\D/g, '').slice(0, 11);
    const value = digits ? Number(digits) / 100 : null;
    this.value.set(value);
    field.value = value == null ? '' : format.format(value);
  }

  protected select(event: Event): void {
    (event.target as HTMLInputElement).select();
  }
}

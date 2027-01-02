import { ChangeDetectionStrategy, Component, effect, input, model, signal } from '@angular/core';

/** Lê número com vírgula ou ponto decimal; nulo quando o texto não é um número válido. */
export function parseNumber(text: string, decimals: number): number | null {
  const clean = text.trim().replace(',', '.');
  if (!/^-?\d+(\.\d*)?$/.test(clean)) return null;
  if ((clean.split('.')[1] ?? '').length > decimals) return null;
  return Number(clean);
}

@Component({
  selector: 'ui-number',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<input
      inputmode="decimal"
      autocomplete="off"
      [attr.aria-label]="label()"
      [attr.data-testid]="testId()"
      [value]="text()"
      [attr.aria-invalid]="invalid() || null"
      (input)="type($event)"
      (focus)="select($event)"
    />
    @if (invalid()) {
      <small class="bad">Use um número com até {{ decimals() }} casas.</small>
    }`,
  styles: `
    :host {
      display: block;
    }
    input {
      text-align: right;
    }
    small {
      font-size: 14px;
    }
  `,
})
export class NumberInput {
  readonly value = model<number | null>(null);
  readonly decimals = input(3);
  readonly label = input<string>();
  readonly testId = input<string>();
  /** Casas sempre mostradas no valor que vem de fora, como os centavos de um preço. */
  readonly minDecimals = input(0);
  protected readonly text = signal('');
  protected readonly invalid = signal(false);

  constructor() {
    // Só reescreve o texto quando o valor mudou por fora, para não atrapalhar quem digita "1,".
    effect(() => {
      const value = this.value();
      if (value !== parseNumber(this.text(), this.decimals()) && !this.invalid())
        this.text.set(
          value == null
            ? ''
            : value.toLocaleString('pt-BR', {
                minimumFractionDigits: this.minDecimals(),
                maximumFractionDigits: this.decimals(),
                useGrouping: false,
              }),
        );
    });
  }

  protected type(event: Event): void {
    const text = (event.target as HTMLInputElement).value;
    const value = parseNumber(text, this.decimals());
    this.text.set(text);
    this.invalid.set(text.trim() !== '' && value === null);
    this.value.set(value);
  }

  protected select(event: Event): void {
    (event.target as HTMLInputElement).select();
  }
}

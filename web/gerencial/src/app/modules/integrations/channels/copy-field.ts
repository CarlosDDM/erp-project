import { ChangeDetectionStrategy, Component, inject, input } from '@angular/core';
import { Toasts } from '@erp/comum/core/toasts';
import { Button } from '@erp/comum/ui/button';

/** Um texto para levar a outro lugar, com o botão de copiar. */
@Component({
  selector: 'app-copy-field',
  imports: [Button],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<span class="label">{{ label() }}</span>
    <div>
      <input readonly [value]="value()" [attr.aria-label]="label()" (focus)="select($event)" />
      <button uiButton kind="secondary" type="button" (click)="copy()">Copiar</button>
    </div>`,
  styles: `
    :host {
      display: block;
    }
    .label {
      display: block;
      margin-bottom: 4px;
      font-weight: 500;
    }
    div {
      display: flex;
      gap: 8px;
    }
    input:not(#_) {
      flex: 1;
      min-width: 0;
      text-overflow: ellipsis;
    }
  `,
})
export class CopyField {
  readonly label = input.required<string>();
  readonly value = input.required<string>();
  private readonly toasts = inject(Toasts);

  protected select(event: Event): void {
    (event.target as HTMLInputElement).select();
  }

  /** Sem HTTPS o navegador não deixa copiar: a pessoa seleciona e copia à mão. */
  protected async copy(): Promise<void> {
    try {
      await navigator.clipboard.writeText(this.value());
      this.toasts.ok('Copiado.');
    } catch {
      this.toasts.error('O navegador não deixou copiar. Selecione o texto e copie.');
    }
  }
}

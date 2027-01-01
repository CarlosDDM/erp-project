import { ChangeDetectionStrategy, Component, input } from '@angular/core';

/** Uma parte da tela sobre o fundo cinza. Botões e filtros do título usam o atributo `actions`. */
@Component({
  selector: 'ui-panel',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `@if (title()) {
      <header>
        <h2>{{ title() }}</h2>
        <ng-content select="[actions]" />
      </header>
    }
    <ng-content />`,
  styles: `
    :host {
      display: block;
      padding: 22px 24px;
      background: var(--paper);
      border-radius: 4px;
    }
    header {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      justify-content: space-between;
      gap: 12px;
      margin-bottom: 14px;
    }
    @media (max-width: 600px) {
      :host {
        padding: 16px;
      }
    }
  `,
})
export class Panel {
  readonly title = input<string>();
}

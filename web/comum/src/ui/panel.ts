import { ChangeDetectionStrategy, Component, booleanAttribute, input } from '@angular/core';

/**
 * Uma parte da tela. Com título (ou `box`) ganha contorno; sem isso só agrupa, porque as tabelas já têm
 * o seu. Botões e filtros do título usam o atributo `actions`.
 */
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
  host: { '[class.card]': 'title() || box()' },
  styles: `
    :host {
      display: block;
    }
    :host(.card) {
      padding: 20px;
      border: 1px solid var(--line);
      border-radius: 8px;
      background: var(--surface);
    }
    header {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      justify-content: space-between;
      gap: 12px;
      margin-bottom: 16px;
    }
    h2 {
      font-size: 17px;
    }
    @media (max-width: 600px) {
      :host(.card) {
        padding: 16px;
      }
    }
  `,
})
export class Panel {
  readonly title = input<string>();
  readonly box = input(false, { transform: booleanAttribute });
}

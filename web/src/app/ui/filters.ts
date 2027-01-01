import { ChangeDetectionStrategy, Component } from '@angular/core';

/**
 * Faixa compacta de filtros. Os campos mostram o nome dentro (primeira opção) e o rótulo fica para a
 * leitura de tela; use `class="labeled"` quando o rótulo precisa aparecer.
 */
@Component({
  selector: 'ui-filters',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: '<ng-content />',
  styles: `
    :host {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      gap: 10px;
      margin-bottom: 16px;
    }
    :host ::ng-deep > form {
      display: contents;
    }
    /* Opções longas, como o caminho de uma categoria, não alargam a faixa. */
    :host ::ng-deep ui-field:not(.labeled) {
      max-width: 240px;
    }
    :host ::ng-deep ui-field:not(.labeled) > label {
      position: absolute;
      width: 1px;
      height: 1px;
      overflow: hidden;
      clip-path: inset(50%);
      white-space: nowrap;
    }
    :host ::ng-deep ui-field.labeled {
      display: flex;
      align-items: center;
      gap: 8px;
    }
    :host ::ng-deep ui-field.labeled > label {
      margin: 0;
      white-space: nowrap;
    }
    :host ::ng-deep ui-field.labeled ui-money,
    :host ::ng-deep ui-field.labeled ui-number {
      width: 120px;
    }
    :host ::ng-deep select {
      width: auto;
      max-width: min(240px, 100%);
      font-weight: 500;
      border-color: var(--edge);
    }
    /* No celular os filtros dividem a linha quando cabem dois. */
    @media (max-width: 600px) {
      :host ::ng-deep ui-field:not(.labeled) {
        flex: 1 1 140px;
        max-width: none;
      }
      :host ::ng-deep ui-field:not(.labeled) select {
        width: 100%;
        max-width: 100%;
      }
    }
  `,
})
export class Filters {}

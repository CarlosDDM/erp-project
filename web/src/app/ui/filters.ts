import { ChangeDetectionStrategy, Component } from '@angular/core';

/** Faixa de filtros acima de uma lista, com os campos alinhados pela base. */
@Component({
  selector: 'ui-filters',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: '<ng-content />',
  styles: `
    :host {
      display: flex;
      flex-wrap: wrap;
      align-items: flex-end;
      gap: 12px 16px;
      margin-bottom: 20px;
    }
    :host ::ng-deep > form {
      display: contents;
    }
  `,
})
export class Filters {}

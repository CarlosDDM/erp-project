import { ChangeDetectionStrategy, Component, effect, inject, input } from '@angular/core';
import { PageTitle } from '../core/page-title';

@Component({
  selector: 'ui-page-header',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<div class="title">
      <h1>{{ title() }}</h1>
      @if (text()) {
        <p class="soft">{{ text() }}</p>
      }
    </div>
    <div class="row actions"><ng-content /></div>`,
  styles: `
    :host {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      justify-content: space-between;
      gap: 12px;
      margin-bottom: 20px;
    }
    p {
      margin-top: 2px;
    }
    .actions:empty {
      display: none;
    }
    /* No celular o título aparece na barra de cima; o h1 continua para a leitura de tela. */
    @media (max-width: 860px) {
      :host-context(app-module-frame) h1 {
        position: absolute;
        width: 1px;
        height: 1px;
        overflow: hidden;
        clip-path: inset(50%);
      }
      :host-context(app-module-frame) {
        margin-bottom: 12px;
      }
      .title:has(h1:only-child) {
        position: absolute;
      }
    }
  `,
})
export class PageHeader {
  readonly title = input.required<string>();
  readonly text = input<string>();

  constructor() {
    const bar = inject(PageTitle);
    effect(() => bar.text.set(this.title()));
  }
}

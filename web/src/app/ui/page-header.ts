import { ChangeDetectionStrategy, Component, input } from '@angular/core';

@Component({
  selector: 'ui-page-header',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<div>
      <h1>{{ title() }}</h1>
      @if (text()) {
        <p class="soft">{{ text() }}</p>
      }
    </div>
    <div class="row"><ng-content /></div>`,
  styles: `
    :host {
      display: flex;
      flex-wrap: wrap;
      align-items: flex-start;
      justify-content: space-between;
      gap: 16px;
      margin-bottom: 24px;
    }
    p {
      margin-top: 4px;
    }
  `,
})
export class PageHeader {
  readonly title = input.required<string>();
  readonly text = input<string>();
}

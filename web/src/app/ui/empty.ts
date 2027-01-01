import { ChangeDetectionStrategy, Component, input } from '@angular/core';

@Component({
  selector: 'ui-empty',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<p>{{ text() }}</p>
    <ng-content />`,
  styles: `
    :host {
      display: grid;
      justify-items: start;
      gap: 12px;
      padding: 24px;
      border-radius: 8px;
      background: var(--bg);
      color: var(--soft);
    }
  `,
})
export class Empty {
  readonly text = input.required<string>();
}

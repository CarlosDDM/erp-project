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
      gap: 14px;
      padding: 28px 24px;
      background: var(--shelf);
      border-radius: 4px;
    }
  `,
})
export class Empty {
  readonly text = input.required<string>();
}

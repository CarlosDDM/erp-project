import { ChangeDetectionStrategy, Component, input } from '@angular/core';

@Component({
  selector: 'ui-stat',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<span>{{ label() }}</span
    ><strong>{{ value() }}</strong>
    @if (note()) {
      <small>{{ note() }}</small>
    }`,
  styles: `
    :host {
      display: grid;
      align-content: start;
      padding-top: 10px;
      border-top: 2px solid var(--ink);
    }
    strong {
      font: 700 32px/1.15 var(--display);
    }
    small {
      font-size: 14px;
      color: var(--soft);
    }
  `,
})
export class Stat {
  readonly label = input.required<string>();
  readonly value = input.required<string>();
  readonly note = input<string>();
}

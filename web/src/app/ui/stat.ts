import { ChangeDetectionStrategy, Component, booleanAttribute, input } from '@angular/core';

@Component({
  selector: 'ui-stat',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<span>{{ label() }}</span
    ><strong>{{ value() }}</strong>
    @if (note()) {
      <small>{{ note() }}</small>
    }`,
  host: { '[class.big]': 'big()' },
  styles: `
    :host {
      display: grid;
      align-content: start;
    }
    span {
      color: var(--soft);
    }
    strong {
      font-size: 24px;
      font-weight: 600;
      line-height: 1.3;
    }
    :host(.big) strong {
      font-size: 38px;
      line-height: 1.2;
    }
    small {
      font-size: 13px;
      color: var(--soft);
    }
  `,
})
export class Stat {
  readonly label = input.required<string>();
  readonly value = input.required<string>();
  readonly note = input<string>();
  readonly big = input(false, { transform: booleanAttribute });
}

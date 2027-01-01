import { ChangeDetectionStrategy, Component, input } from '@angular/core';

@Component({
  selector: 'button[uiButton], a[uiButton]',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: '<ng-content />',
  host: {
    '[class]': 'kind()',
    '[attr.aria-busy]': 'busy() || null',
    '[attr.aria-disabled]': 'busy() || null',
  },
  styles: `
    :host {
      display: inline-flex;
      align-items: center;
      justify-content: center;
      gap: 10px;
      min-height: 44px;
      padding: 8px 18px;
      border: 2px solid var(--ink);
      border-radius: 4px;
      background: var(--ink);
      color: #fff;
      font:
        600 16px/1.2 Barlow,
        Arial,
        sans-serif;
      text-decoration: none;
      cursor: pointer;
      white-space: nowrap;
    }
    :host(:hover) {
      background: #3a372e;
    }
    :host(.secondary) {
      background: transparent;
      color: var(--ink);
    }
    :host(.secondary:hover),
    :host(.quiet:hover) {
      background: var(--shelf);
    }
    :host(.quiet) {
      background: transparent;
      color: var(--ink);
      border-color: transparent;
      text-decoration: underline;
      text-underline-offset: 4px;
      padding-inline: 10px;
    }
    :host(.danger) {
      background: var(--red);
      border-color: var(--red);
    }
    :host(.danger:hover) {
      background: #8f0b20;
    }
    :host(:disabled),
    :host([aria-busy='true']) {
      opacity: 0.45;
      cursor: not-allowed;
    }
    :host([aria-busy='true']) {
      pointer-events: none;
    }
  `,
})
export class Button {
  readonly kind = input<'primary' | 'secondary' | 'danger' | 'quiet'>('primary');
  readonly busy = input(false);
}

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
      gap: 8px;
      min-height: 40px;
      padding: 6px 16px;
      border: 1px solid var(--action);
      border-radius: 6px;
      background: var(--action);
      color: #fff;
      font: 600 15px/1.2 var(--sans);
      text-decoration: none;
      cursor: pointer;
      white-space: nowrap;
    }
    :host(:hover) {
      background: var(--action-deep);
      color: #fff;
    }
    :host(.secondary) {
      background: var(--surface);
      border-color: var(--edge);
      color: var(--ink);
      font-weight: 500;
    }
    :host(.secondary:hover),
    :host(.quiet:hover) {
      background: var(--bg);
    }
    :host(.quiet) {
      background: transparent;
      color: var(--action);
      border-color: transparent;
      font-weight: 500;
      padding-inline: 10px;
    }
    :host(.danger) {
      background: var(--red);
      border-color: var(--red);
    }
    :host(.danger:hover) {
      background: #8f1426;
    }
    :host(:disabled),
    :host([aria-busy='true']) {
      opacity: 0.45;
      cursor: not-allowed;
    }
    :host([aria-busy='true']) {
      pointer-events: none;
    }
    @media (pointer: coarse), (max-width: 600px) {
      :host {
        min-height: 44px;
      }
    }
  `,
})
export class Button {
  readonly kind = input<'primary' | 'secondary' | 'danger' | 'quiet'>('primary');
  readonly busy = input(false);
}

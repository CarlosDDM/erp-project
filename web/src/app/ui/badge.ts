import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { labelOf } from '../core/format';

const tones: Record<string, string> = {
  Approved: 'good',
  Received: 'good',
  Open: 'good',
  Pending: 'wait',
  Sent: 'wait',
  Canceled: 'off',
  Closed: 'off',
  Desabilitado: 'off',
};

@Component({
  selector: 'ui-badge',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: '{{ text() }}',
  host: { '[class]': 'tone()' },
  styles: `
    :host {
      display: inline-block;
      padding: 2px 10px;
      border: 1px solid currentColor;
      border-radius: 3px;
      font-size: 14px;
      font-weight: 600;
      white-space: nowrap;
    }
    :host(.good) {
      color: var(--green);
    }
    :host(.wait) {
      background: var(--tag);
      border-color: var(--tag);
    }
    :host(.off) {
      color: var(--soft);
    }
  `,
})
export class Badge {
  readonly value = input.required<string>();
  protected readonly text = computed(() => labelOf(this.value()));
  protected readonly tone = computed(() => tones[this.value()] ?? '');
}

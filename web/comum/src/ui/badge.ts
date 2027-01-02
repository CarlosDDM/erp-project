import {
  ChangeDetectionStrategy,
  Component,
  booleanAttribute,
  computed,
  input,
} from '@angular/core';
import { labelOf } from '../core/format';
import { Icon } from './icon';

const tones: Record<string, string> = {
  Pending: 'info',
  Sent: 'info',
  Open: 'info',
  Canceled: 'bad',
  Approved: 'good',
  Received: 'good',
  AwaitingCount: 'info',
  Counted: 'info',
  Divergent: 'bad',
  Completed: 'good',
  Reversed: 'bad',
};

/** Selo curto. Sempre com texto: a cor nunca diz sozinha. */
@Component({
  selector: 'ui-badge',
  imports: [Icon],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `@if (lock()) {
      <ui-icon name="lock" />
    }
    {{ text() ?? label() }}`,
  host: { '[class]': 'tone() ?? auto()' },
  styles: `
    :host {
      display: inline-flex;
      align-items: center;
      gap: 6px;
      min-height: 24px;
      padding: 1px 8px;
      border-radius: 4px;
      background: var(--neutral);
      color: var(--soft);
      font-size: 13px;
      font-weight: 600;
      line-height: 1.3;
      white-space: nowrap;
    }
    :host(.bad) {
      background: var(--red-tint);
      color: var(--red);
    }
    :host(.info) {
      background: var(--tint);
      color: var(--action);
    }
    :host(.good) {
      color: var(--green);
    }
    ui-icon {
      font-size: 10px;
    }
  `,
})
export class Badge {
  readonly value = input('');
  readonly text = input<string>();
  readonly tone = input<'bad' | 'info' | 'good' | 'neutral'>();
  readonly lock = input(false, { transform: booleanAttribute });
  protected readonly label = computed(() => labelOf(this.value()));
  protected readonly auto = computed(() => tones[this.value()] ?? 'neutral');
}

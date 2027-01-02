import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import type { Schema } from '../../../core/api/api';

const STEPS = ['Nota', 'Conferência', 'Diferenças', 'No estoque'];

/** Em que ponto a nota está. Os passos feitos ganham um visto. */
@Component({
  selector: 'app-receipt-steps',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<ol aria-label="Etapas da entrada">
    @for (s of steps; track s; let i = $index) {
      <li
        [class.done]="i < current()"
        [class.on]="i === current()"
        [attr.aria-current]="i === current() ? 'step' : null"
      >
        <b aria-hidden="true">{{ i < current() ? '✓' : i + 1 }}</b>{{ s }}
        @if (i < current()) {
          <span class="sr-only">(feito)</span>
        }
      </li>
    }
  </ol>`,
  styles: `
    ol {
      display: flex;
      flex-wrap: wrap;
      gap: 8px 28px;
      margin: 0 0 20px;
      padding: 0;
      list-style: none;
      color: var(--soft);
    }
    li {
      display: flex;
      align-items: center;
      gap: 8px;
    }
    b {
      display: inline-grid;
      place-items: center;
      width: 26px;
      height: 26px;
      border: 1px solid var(--edge);
      border-radius: 50%;
      font-size: 13px;
    }
    .on {
      color: var(--action);
      font-weight: 600;
    }
    .on b {
      border: 2px solid var(--action);
    }
    .done {
      color: var(--ink);
    }
    .done b {
      border-color: var(--action);
      background: var(--action);
      color: #fff;
    }
  `,
})
export class ReceiptSteps {
  readonly status = input.required<Schema['GoodsReceiptStatus']>();
  protected readonly steps = STEPS;
  protected readonly current = computed(
    () =>
      ({
        Draft: 0,
        AwaitingCount: 1,
        Counted: 2,
        Divergent: 2,
        Completed: 4,
        Reversed: 4,
        Canceled: 0,
      })[this.status()],
  );
}

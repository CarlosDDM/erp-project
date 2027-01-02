import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { FORMATS } from '@erp/comum/core/format';

/** O único amarelo do sistema: o valor que o cliente vai pagar. */
@Component({
  selector: 'app-total-tag',
  imports: [FORMATS],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<span>{{ label() }}</span
    ><strong data-testid="total" aria-live="polite">{{ value() | money }}</strong>`,
  styles: `
    :host {
      display: flex;
      flex-wrap: wrap;
      align-items: baseline;
      justify-content: space-between;
      column-gap: 12px;
      padding: 12px 16px;
      border-radius: 8px;
      background: var(--total);
      color: var(--ink);
    }
    span {
      font-size: 18px;
      font-weight: 600;
    }
    strong {
      margin-left: auto;
      font-size: clamp(36px, 4vw, 48px);
      font-weight: 700;
      line-height: 1.1;
      letter-spacing: -0.02em;
      white-space: nowrap;
    }
  `,
})
export class TotalTag {
  readonly value = input.required<number>();
  readonly label = input('Total');
}

import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { FORMATS } from '../../../core/format';

/** A etiqueta de preço: reservada ao valor que o cliente vai pagar. */
@Component({
  selector: 'app-total-tag',
  imports: [FORMATS],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<i></i><span>{{ label() }}</span
    ><strong data-testid="total" aria-live="polite">{{ value() | money }}</strong>`,
  styles: `
    :host {
      position: relative;
      display: grid;
      padding: 14px 20px 14px 64px;
      background: var(--tag);
      color: var(--ink);
      clip-path: polygon(40px 0, 100% 0, 100% 100%, 40px 100%, 0 50%);
    }
    i {
      position: absolute;
      left: 30px;
      top: calc(50% - 8px);
      width: 16px;
      height: 16px;
      border-radius: 50%;
      background: #fff;
    }
    span {
      font-weight: 600;
      text-align: right;
    }
    strong {
      font: 700 clamp(44px, 5vw, 68px)/1 var(--display);
      text-align: right;
      white-space: nowrap;
    }
  `,
})
export class TotalTag {
  readonly value = input.required<number>();
  readonly label = input('Total');
}

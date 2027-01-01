import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import type { Schema } from '../../../core/api/api';
import { FORMATS } from '../../../core/format';
import { ProductThumb } from '../../../ui/product-thumb';

/** Um produto apoiado na prateleira, com a etiqueta de preço presa no trilho. */
@Component({
  selector: 'button[appShelfProduct]',
  imports: [FORMATS, ProductThumb],
  changeDetection: ChangeDetectionStrategy.OnPush,
  // Continua clicável e focável: ao escolher, o caixa vê o motivo.
  host: { '[attr.aria-disabled]': 'blocked() || null' },
  template: `<ui-product-thumb [name]="product().name" [image]="product().imageUrl" /><span
      class="name"
      >{{ product().name }}</span
    >
    <span class="rail"
      ><b [class.none]="!product().currentPrice" [class.off]="blocked()">
        @if (blocked()) {
          Venda bloqueada
        } @else if (product().currentPrice; as price) {
          {{ price.price | money }}
          @if (product().type !== 'Unit') {
            <small>/{{ product().type === 'Kg' ? 'kg' : 'L' }}</small>
          }
        } @else {
          Sem preço
        }
      </b></span
    >`,
  styles: `
    :host {
      display: grid;
      grid-template-rows: auto 1fr auto;
      align-items: end;
      padding: 14px 0 0;
      border: 0;
      background: none;
      color: inherit;
      font: inherit;
      text-align: center;
      cursor: pointer;
    }
    :host(:disabled),
    :host([aria-disabled='true']) {
      cursor: not-allowed;
    }
    :host(:disabled) ui-product-thumb,
    :host(:disabled) .name,
    :host([aria-disabled='true']) ui-product-thumb,
    :host([aria-disabled='true']) .name {
      opacity: 0.45;
    }
    ui-product-thumb {
      width: 88px;
      height: 88px;
      margin: 0 auto 8px;
      transition: transform 0.12s;
    }
    :host(:hover:enabled) ui-product-thumb {
      transform: translateY(-5px);
    }
    :host(:active:enabled) ui-product-thumb {
      transform: translateY(0);
    }
    .name {
      display: -webkit-box;
      align-self: start;
      height: 2.5em;
      margin: 0 8px 8px;
      overflow: hidden;
      font-weight: 500;
      font-size: 15px;
      line-height: 1.25;
      -webkit-box-orient: vertical;
      -webkit-line-clamp: 2;
    }
    .rail {
      display: block;
      height: 34px;
      background: linear-gradient(var(--steel) 0 8px, transparent 8px);
    }
    b {
      display: inline-block;
      padding: 4px 12px 3px;
      background: var(--tag);
      font: 700 21px/1.1 var(--display);
      white-space: nowrap;
    }
    b small {
      font-size: 15px;
    }
    b.none {
      background: var(--steel);
      font-size: 16px;
    }
    b.off {
      background: var(--red);
      color: #fff;
      font-size: 16px;
    }
  `,
})
export class ShelfProduct {
  readonly product = input.required<Schema['ProductResponse']>();
  readonly blocked = input(false);
}

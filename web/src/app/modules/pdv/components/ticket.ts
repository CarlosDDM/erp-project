import { ChangeDetectionStrategy, Component, inject, output } from '@angular/core';
import { FORMATS } from '../../../core/format';
import { UI } from '../../../ui';
import { OrderItem, SaleStore } from '../services/sale.store';
import { TotalTag } from './total-tag';

/** A venda como um cupom: itens, total e o que fazer com ela. */
@Component({
  selector: 'app-ticket',
  imports: [UI, FORMATS, TotalTag],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: ` <header>
      <h2>{{ sale.order() ? 'Venda ' + sale.order()!.id : 'Nova venda' }}</h2>
      <span class="soft"
        ><b data-testid="itens">{{ sale.items().length }}</b>
        {{ sale.items().length === 1 ? 'item' : 'itens' }}</span
      >
    </header>
    <div class="paper">
      @if (sale.items().length) {
        <ul>
          @for (i of sale.items(); track i.id) {
            <li [class.last]="i.productId === sale.last()">
              <span class="name">{{ i.productName }}</span><b class="sum">{{ i.total | money }}</b>
              <span class="soft"
                >{{ i.quantity | qty }} x {{ i.unitPrice | money }}
                @if (i.discount) {
                  , menos {{ i.discount | money }}
                }
              </span>
              <span class="tools"
                ><button
                  type="button"
                  [attr.aria-label]="'Alterar ' + i.productName"
                  (click)="edit.emit(i)"
                >
                  Alterar</button
                ><button
                  type="button"
                  [attr.aria-label]="'Remover ' + i.productName"
                  (click)="sale.remove(i.productId)"
                >
                  Remover
                </button></span
              >
            </li>
          }
        </ul>
      } @else {
        <div class="free">
          <ui-icon name="barcode" />
          <h1>Caixa livre</h1>
          <p class="soft">Leia um código ou toque em um produto.</p>
        </div>
      }
    </div>
    <footer>
      @if (sale.discount()) {
        <p class="off">
          <span>Descontos</span><b>{{ sale.discount() | money }}</b>
        </p>
      }
      <app-total-tag [value]="sale.total()" />
      <button
        uiButton
        type="button"
        class="pay"
        data-testid="receber"
        [disabled]="!sale.canPay()"
        (click)="pay.emit()"
      >
        <ui-icon name="money" /> Receber <kbd>F4</kbd>
      </button>
      <div class="two">
        <button
          uiButton
          kind="secondary"
          type="button"
          [disabled]="!sale.items().length"
          (click)="hold.emit()"
        >
          Deixar em espera <kbd>F8</kbd>
        </button>
        <button
          uiButton
          kind="quiet"
          type="button"
          [disabled]="!sale.order()"
          (click)="discard.emit()"
        >
          Cancelar esta venda
        </button>
      </div>
      @if (sale.held().length) {
        <button uiButton kind="secondary" type="button" class="held" (click)="showHeld.emit()">
          <ui-icon name="pause" /> Vendas em espera ({{ sale.held().length }})
        </button>
      }
    </footer>`,
  styles: `
    :host {
      display: grid;
      grid-template-rows: auto minmax(0, 1fr) auto;
      height: 100%;
      padding: 18px;
      background: var(--paper);
    }
    header {
      display: flex;
      align-items: baseline;
      justify-content: space-between;
      padding-bottom: 10px;
      border-bottom: 2px dashed var(--steel);
    }
    .paper {
      overflow: auto;
    }
    ul {
      margin: 0;
      padding: 0;
      list-style: none;
    }
    li {
      display: grid;
      grid-template-columns: 1fr auto;
      gap: 0 12px;
      padding: 10px 8px 4px;
      border-bottom: 1px solid var(--line);
    }
    li.last {
      background: #fff6cc;
    }
    .name {
      font-weight: 600;
    }
    .sum {
      text-align: right;
    }
    .tools {
      display: flex;
      justify-content: flex-end;
    }
    .tools button {
      min-height: 36px;
      padding: 0 8px;
      border: 0;
      background: none;
      color: var(--blue);
      font:
        500 15px Barlow,
        sans-serif;
      text-decoration: underline;
      text-underline-offset: 3px;
      cursor: pointer;
    }
    .tools button:last-child {
      margin-right: -8px;
    }
    .free {
      display: grid;
      place-content: center;
      justify-items: center;
      height: 100%;
      min-height: 200px;
      text-align: center;
    }
    .free ui-icon {
      font-size: 54px;
      color: var(--steel);
    }
    .free h1 {
      font-size: 44px;
    }
    footer {
      display: grid;
      gap: 10px;
      padding-top: 12px;
      border-top: 2px dashed var(--steel);
    }
    .off {
      display: flex;
      justify-content: space-between;
      max-width: none;
    }
    .pay {
      min-height: 64px;
      font-size: 22px;
    }
    .two {
      display: grid;
      grid-template-columns: 1.25fr 1fr;
      gap: 6px;
    }
    .two button {
      padding-inline: 8px;
      white-space: normal;
    }
    kbd {
      padding: 1px 7px;
      border: 1px solid currentColor;
      border-radius: 3px;
      font:
        500 14px Barlow,
        sans-serif;
    }
    @media (pointer: coarse) {
      kbd {
        display: none;
      }
    }
  `,
})
export class Ticket {
  protected readonly sale = inject(SaleStore);
  readonly edit = output<OrderItem>();
  readonly pay = output<void>();
  readonly hold = output<void>();
  readonly discard = output<void>();
  readonly showHeld = output<void>();
}

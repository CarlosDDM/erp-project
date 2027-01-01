import { ChangeDetectionStrategy, Component, inject, linkedSignal, output } from '@angular/core';
import { FORMATS } from '../../../core/format';
import { lineName, packagesOf } from '../../../shared/catalog/packaging';
import { PaymentMethod } from '../../../shared/sales/payment-methods';
import { UI } from '../../../ui';
import { OrderItem, SaleStore, lineKey } from '../services/sale.store';
import { TotalTag } from './total-tag';
import { Unconfirmed } from './unconfirmed';

/** Formas de receber direto da venda, com a tecla de cada uma. */
export const PAY_BUTTONS: { method: PaymentMethod; label: string; key: string }[] = [
  { method: 'Cash', label: 'Dinheiro', key: 'F4' },
  { method: 'Pix', label: 'Pix', key: 'F5' },
  { method: 'DebitCard', label: 'Débito', key: 'F6' },
  { method: 'CreditCard', label: 'Crédito', key: 'F7' },
];

/** A venda: itens, total e o que fazer com ela. */
@Component({
  selector: 'app-ticket',
  imports: [UI, FORMATS, TotalTag, Unconfirmed],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<header>
      <h2>{{ sale.order() ? 'Venda ' + sale.order()!.id : 'Nova venda' }}</h2>
      <span class="soft"
        ><b data-testid="itens">{{ sale.items().length }}</b>
        {{ sale.items().length === 1 ? 'item' : 'itens' }}</span
      >
    </header>
    <div class="items">
      @if (sale.items().length) {
        <ul>
          @for (i of sale.items(); track i.id) {
            <li [class.selected]="key(i) === selected()">
              <button
                type="button"
                class="line"
                [attr.aria-expanded]="key(i) === selected()"
                (click)="selected.set(key(i))"
              >
                <span class="name">{{ name(i) }}</span><b>{{ i.total | money }}</b>
                <span class="soft"
                  >{{ packages(i) | qty }} x {{ i.unitPrice | money }}
                  @if (i.packagingName) {
                    ({{ i.quantity | qty }} un.)
                  }
                  @if (i.discount) {
                    , menos {{ i.discount | money }}
                  }
                </span>
                @if (missing(i); as n) {
                  <span class="short"
                    >Vendido de {{ i.saleMultiple }} em {{ i.saleMultiple }}: faltam {{ n }}</span
                  >
                }
              </button>
              @if (key(i) === selected()) {
                <div class="tools">
                  <button
                    uiButton
                    kind="secondary"
                    type="button"
                    [attr.aria-label]="'Alterar ' + name(i)"
                    (click)="edit.emit(i)"
                  >
                    Alterar</button
                  ><button
                    uiButton
                    kind="secondary"
                    type="button"
                    class="remove"
                    [attr.aria-label]="'Remover ' + name(i)"
                    (click)="sale.remove(i)"
                  >
                    Remover
                  </button>
                </div>
              }
            </li>
          }
        </ul>
      } @else {
        <div class="free">
          <h2>Caixa livre</h2>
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
      @if (sale.unconfirmed()) {
        <app-unconfirmed [busy]="sale.busy()" (check)="sale.recheck()" />
      }
      <div class="pay">
        @for (p of payButtons; track p.method) {
          <button
            uiButton
            [kind]="p.method === 'Cash' ? 'primary' : 'secondary'"
            type="button"
            [attr.data-testid]="'receber-' + p.method"
            [attr.aria-keyshortcuts]="p.key"
            [disabled]="!sale.canPay()"
            (click)="pay.emit(p.method)"
          >
            <span>{{ p.label }}</span><kbd aria-hidden="true">{{ p.key }}</kbd>
          </button>
        }
      </div>
      <div class="two">
        <button
          uiButton
          kind="secondary"
          type="button"
          aria-keyshortcuts="F8"
          [disabled]="!sale.items().length || !!sale.unconfirmed()"
          (click)="hold.emit()"
        >
          Deixar em espera
        </button>
        <button
          uiButton
          kind="secondary"
          type="button"
          class="remove"
          [disabled]="!sale.order() || !!sale.unconfirmed()"
          (click)="discard.emit()"
        >
          Cancelar venda
        </button>
      </div>
      @if (sale.held().length) {
        <button uiButton kind="secondary" type="button" (click)="showHeld.emit()">
          Vendas em espera ({{ sale.held().length }})
        </button>
      }
    </footer>`,
  styles: `
    :host {
      display: grid;
      grid-template-rows: auto minmax(0, 1fr) auto;
      height: 100%;
      background: var(--surface);
    }
    header {
      display: flex;
      align-items: center;
      justify-content: space-between;
      padding: 16px 20px;
      border-bottom: 1px solid var(--line);
    }
    .items {
      overflow: auto;
    }
    ul {
      margin: 0;
      padding: 0;
      list-style: none;
    }
    li {
      border-bottom: 1px solid var(--line);
    }
    li.selected {
      background: #eef2fb;
    }
    .line {
      display: grid;
      grid-template-columns: 1fr auto;
      gap: 0 12px;
      width: 100%;
      padding: 12px 20px;
      border: 0;
      background: none;
      color: inherit;
      font: inherit;
      text-align: left;
      cursor: pointer;
    }
    .short {
      grid-column: 1 / -1;
      color: var(--red);
      font-size: 14px;
      font-weight: 600;
    }
    .line:focus-visible {
      outline-offset: -3px;
    }
    .line .name,
    .line b {
      font-size: 17px;
    }
    .name {
      font-weight: 500;
    }
    .line b {
      text-align: right;
    }
    .tools {
      display: flex;
      justify-content: flex-end;
      gap: 8px;
      padding: 0 20px 12px;
    }
    .tools button {
      min-height: 44px;
    }
    .remove:not(:disabled) {
      color: var(--red);
    }
    .free {
      display: grid;
      place-content: center;
      justify-items: center;
      gap: 4px;
      height: 100%;
      min-height: 140px;
      padding: 20px;
      text-align: center;
    }
    footer {
      display: grid;
      gap: 10px;
      padding: 16px 20px 20px;
    }
    .off {
      display: flex;
      justify-content: space-between;
      max-width: none;
    }
    .pay,
    .two {
      display: grid;
      grid-template-columns: repeat(2, minmax(0, 1fr));
      gap: 10px;
    }
    .pay button {
      justify-content: space-between;
      min-height: 60px;
      padding: 0 16px;
      border-color: var(--action);
      font-size: 18px;
      font-weight: 600;
    }
    .pay button.secondary {
      color: var(--action);
    }
    .two button {
      min-height: 48px;
      white-space: normal;
    }
    kbd {
      font: 500 14px var(--sans);
    }
    /* Sem teclado, as teclas F4 a F7 não servem para nada. */
    @media (pointer: coarse), (max-width: 760px) {
      .pay button {
        justify-content: center;
      }
      kbd {
        display: none;
      }
    }
    @media (max-height: 760px) {
      header,
      footer {
        padding-block: 10px;
      }
      footer {
        gap: 8px;
      }
      .pay button {
        min-height: 48px;
      }
      .two button {
        min-height: 44px;
      }
    }
  `,
})
export class Ticket {
  protected readonly sale = inject(SaleStore);
  protected readonly payButtons = PAY_BUTTONS;
  protected readonly name = lineName;
  protected readonly packages = packagesOf;
  /** A linha aberta: a última lida, até o operador tocar em outra. */
  protected readonly selected = linkedSignal(() => {
    const last = this.sale.items().at(-1);
    return this.sale.last() ?? (last ? this.key(last) : null);
  });

  protected key(item: OrderItem): string {
    return lineKey(item.productId, item.packagingId);
  }

  /** Quantas unidades faltam para o produto, somando avulso e embalagens, fechar o múltiplo. */
  protected missing(item: OrderItem): number {
    if (!item.saleMultiple) return 0;
    const units = this.sale
      .items()
      .filter((i) => i.productId === item.productId)
      .reduce((sum, i) => sum + i.quantity, 0);
    const over = units % item.saleMultiple;
    return over ? item.saleMultiple - over : 0;
  }
  readonly edit = output<OrderItem>();
  readonly pay = output<PaymentMethod>();
  readonly hold = output<void>();
  readonly discard = output<void>();
  readonly showHeld = output<void>();
}

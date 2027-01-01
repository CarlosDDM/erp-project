import { ChangeDetectionStrategy, Component, computed, inject, input, signal } from '@angular/core';
import { Schema } from '../../../core/api/api';
import { SaleStore } from '../services/sale.store';
import { FORMATS } from '../../../core/format';
import { PAYMENT_METHODS, PaymentMethod } from '../../../shared/sales/payment-methods';
import { UI } from '../../../ui';
import { TotalTag } from './total-tag';
import { Unconfirmed } from './unconfirmed';

export interface PaymentLine {
  method: PaymentMethod;
  amount: number;
}

const cents = (value: number): number => Math.round(value * 100);

/** Quanto falta e o troco. O troco só sai do dinheiro, como na API. */
export function settle(total: number, lines: PaymentLine[]): { left: number; change: number } {
  const difference = cents(total) - lines.reduce((sum, l) => sum + cents(l.amount), 0);
  return { left: Math.max(0, difference) / 100, change: Math.max(0, -difference) / 100 };
}

@Component({
  selector: 'app-payment',
  imports: [UI, FORMATS, TotalTag, Unconfirmed],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<div class="stack">
    <app-total-tag
      [value]="balance().left || balance().change"
      [label]="balance().left ? 'Falta receber' : balance().change ? 'Troco' : 'Pago'"
    />
    @if (lines().length) {
      <ul>
        @for (l of lines(); track $index) {
          <li>
            <span>{{ l.method | label }}</span><b>{{ l.amount | money }}</b>
            <button
              uiButton
              kind="quiet"
              type="button"
              [attr.aria-label]="'Remover ' + (l.method | label)"
              (click)="remove($index)"
            >
              Remover
            </button>
          </li>
        }
      </ul>
    }
    @if (balance().left) {
      <form class="stack" (submit)="$event.preventDefault(); add(method())">
        <div class="methods" role="group" aria-label="Forma de pagamento">
          @for (m of methods; track m) {
            <button type="button" [attr.aria-pressed]="method() === m" (click)="choose(m)">
              {{ m | label }}
            </button>
          }
        </div>
        <div class="row add">
          <ui-field [label]="method() === 'Cash' ? 'Valor entregue pelo cliente' : 'Valor'"
            ><ui-money testId="valor-pago" [(value)]="amount"
          /></ui-field>
          <button uiButton kind="secondary">Adicionar</button>
        </div>
      </form>
    }
    @if (sale.unconfirmed()) {
      <app-unconfirmed [busy]="sale.busy()" (check)="sale.recheck()" />
    }
    <button
      uiButton
      type="button"
      data-testid="concluir"
      [busy]="sale.busy()"
      [disabled]="balance().left > 0 || !!sale.unconfirmed()"
      (click)="finish()"
    >
      Concluir venda
    </button>
  </div>`,
  styles: `
    ul {
      margin: 0;
      padding: 0;
      list-style: none;
    }
    li {
      display: flex;
      align-items: center;
      gap: 12px;
      border-bottom: 1px solid var(--line);
    }
    li span {
      flex: 1;
    }
    .methods {
      display: grid;
      grid-template-columns: 1fr 1fr;
      gap: 8px;
    }
    .methods button {
      min-height: 52px;
      border: 1px solid var(--edge);
      border-radius: 6px;
      background: var(--surface);
      font: inherit;
      font-weight: 600;
      cursor: pointer;
    }
    .methods button[aria-pressed='true'] {
      border-color: var(--action);
      background: var(--tint);
      color: var(--action);
    }
    .add {
      align-items: flex-end;
      flex-wrap: nowrap;
    }
    .add ui-field {
      flex: 1;
    }
  `,
})
export class Payment {
  readonly order = input.required<Schema['OrderResponse']>();
  protected readonly sale = inject(SaleStore);
  protected readonly methods = PAYMENT_METHODS;
  protected readonly method = signal<PaymentMethod>('Cash');
  protected readonly lines = signal<PaymentLine[]>([]);
  protected readonly amount = signal<number | null>(null);
  protected readonly balance = computed(() => settle(this.order().amount, this.lines()));

  protected choose(method: PaymentMethod): void {
    this.method.set(method);
    // Cartão e Pix quase sempre pagam o que falta; em dinheiro o valor é o que o cliente entrega.
    this.amount.set(method === 'Cash' ? null : this.balance().left);
  }

  protected add(method: PaymentMethod): void {
    const left = this.balance().left;
    const amount = this.amount() ?? left;
    if (amount <= 0) return;

    const valid = method === 'Cash' ? amount : Math.min(amount, left);
    this.lines.update((list) => {
      const same = method === 'Cash' ? list.find((l) => l.method === 'Cash') : undefined;
      return same
        ? list.map((l) =>
            l === same ? { ...l, amount: (cents(l.amount) + cents(valid)) / 100 } : l,
          )
        : [...list, { method, amount: valid }];
    });
    this.amount.set(null);
  }

  protected remove(index: number): void {
    this.lines.update((list) => list.filter((_, i) => i !== index));
  }

  protected finish(): void {
    void this.sale.pay(this.lines());
  }
}

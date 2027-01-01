import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
  output,
  signal,
} from '@angular/core';
import type { Schema } from '../../../core/api/api';
import { FORMATS } from '../../../core/format';
import { mediaQuery } from '../../../core/media';
import { PaymentMethod } from '../../../shared/sales/payment-methods';
import { UI } from '../../../ui';
import { SaleStore } from '../services/sale.store';
import { settle } from './payment';
import { Unconfirmed } from './unconfirmed';

/** Valores de nota que cobrem a venda, do mais próximo ao mais alto. */
export function noteSuggestions(total: number): number[] {
  const values = [5, 10, 20, 50, 100, 200].map((note) => Math.ceil(total / note) * note);
  return [...new Set(values)]
    .filter((value) => value > total)
    .sort((a, b) => a - b)
    .slice(0, 4);
}

/**
 * Receber o valor inteiro em uma forma. Cartão e Pix pedem uma confirmação, para um toque sem querer não
 * finalizar; em dinheiro, o valor exato ou uma nota finalizam de uma vez e o troco aparece.
 */
@Component({
  selector: 'app-quick-pay',
  imports: [UI, FORMATS, Unconfirmed],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<div class="stack">
    <p class="due">
      <span>Total</span><strong>{{ total() | money }}</strong>
    </p>
    @if (sale.unconfirmed()) {
      <app-unconfirmed [busy]="sale.busy()" (check)="sale.recheck()" />
    }
    @if (method() === 'Cash') {
      <form class="cash" (submit)="$event.preventDefault(); finish(received() ?? total())">
        <ui-field label="Valor entregue pelo cliente"
          ><ui-money testId="valor-pago" [(value)]="received"
        /></ui-field>
        @if (received() !== null) {
          <p class="change" role="status">
            @if (balance().left) {
              Faltam {{ balance().left | money }}
            } @else {
              Troco {{ balance().change | money }}
            }
          </p>
          <button
            uiButton
            data-testid="concluir"
            [busy]="sale.busy()"
            [disabled]="balance().left > 0 || !!sale.unconfirmed()"
          >
            Concluir venda
          </button>
        }
      </form>
      <button
        uiButton
        type="button"
        class="exact"
        data-testid="exato"
        [attr.data-autofocus]="touch() || null"
        [kind]="received() === null ? 'primary' : 'secondary'"
        [busy]="sale.busy()"
        [disabled]="!!sale.unconfirmed()"
        (click)="finish(total())"
      >
        Valor exato: {{ total() | money }}
      </button>
      <div class="notes" role="group" aria-label="Notas">
        @for (note of notes(); track note) {
          <button
            type="button"
            [disabled]="sale.busy() || !!sale.unconfirmed()"
            (click)="finish(note)"
          >
            <b>{{ note | money }}</b><span>troco {{ changeOf(note) | money }}</span>
          </button>
        }
      </div>
    } @else {
      <p class="soft">Confira o pagamento na maquininha ou no aplicativo antes de confirmar.</p>
      <button
        uiButton
        type="button"
        class="exact"
        data-testid="concluir"
        data-autofocus
        [busy]="sale.busy()"
        [disabled]="!!sale.unconfirmed()"
        (click)="finish(total())"
      >
        Confirmar {{ method() | label }}
      </button>
    }
    <button uiButton kind="quiet" type="button" (click)="split.emit()">Dividir pagamento</button>
  </div>`,
  styles: `
    .due {
      display: flex;
      align-items: baseline;
      justify-content: space-between;
      max-width: none;
    }
    strong {
      font-size: 32px;
      font-weight: 700;
    }
    .cash {
      display: grid;
      gap: 10px;
    }
    .change {
      font-size: 22px;
      font-weight: 600;
    }
    .exact {
      min-height: 56px;
      font-size: 17px;
    }
    .notes {
      display: grid;
      grid-template-columns: 1fr 1fr;
      gap: 8px;
    }
    .notes button {
      display: grid;
      min-height: 56px;
      padding: 6px 12px;
      border: 1px solid var(--edge);
      border-radius: 6px;
      background: var(--surface);
      color: var(--ink);
      font: inherit;
      cursor: pointer;
    }
    .notes button:hover {
      border-color: var(--action);
    }
    .notes b {
      font-size: 17px;
      font-weight: 600;
    }
    .notes span {
      font-size: 14px;
      color: var(--soft);
    }
  `,
})
export class QuickPay {
  readonly order = input.required<Schema['OrderResponse']>();
  readonly method = input.required<PaymentMethod>();
  readonly split = output<void>();
  protected readonly sale = inject(SaleStore);
  protected readonly received = signal<number | null>(null);
  /** No toque, focar o campo abriria o teclado por cima dos botões. */
  protected readonly touch = mediaQuery('(pointer: coarse)');
  protected readonly total = computed(() => this.order().amount);
  protected readonly notes = computed(() => noteSuggestions(this.total()));
  protected readonly balance = computed(() =>
    settle(this.total(), [{ method: 'Cash', amount: this.received() ?? 0 }]),
  );

  protected changeOf(note: number): number {
    return settle(this.total(), [{ method: 'Cash', amount: note }]).change;
  }

  protected finish(amount: number): void {
    if (settle(this.total(), [{ method: this.method(), amount }]).left > 0) return;
    void this.sale.pay([{ method: this.method(), amount }]);
  }
}

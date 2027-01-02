import { ChangeDetectionStrategy, Component, inject, input, output } from '@angular/core';
import { Toasts } from '@erp/comum/core/toasts';
import { UI } from '@erp/comum/ui';
import type { Order } from '../services/sale.store';
import { Receipt } from './receipt';
import { TotalTag } from './total-tag';

/** Só existe no programa instalado do PDV (desktop/), que imprime sem abrir a janela de impressão. */
interface Program {
  printReceipt(): Promise<{ ok: boolean; message?: string }>;
}

@Component({
  selector: 'app-sale-done',
  imports: [UI, Receipt, TotalTag],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<div class="stack">
    <app-total-tag
      [value]="order().change"
      [label]="order().change ? 'Troco' : 'Sem troco'"
    /><app-receipt [order]="order()" />
    <div class="row end">
      <button uiButton kind="secondary" type="button" (click)="print()">Imprimir</button
      ><button uiButton type="button" data-testid="nova-venda" (click)="next.emit()">
        Nova venda
      </button>
    </div>
  </div>`,
})
export class SaleDone {
  readonly order = input.required<Order>();
  readonly next = output<void>();
  private readonly toasts = inject(Toasts);

  protected async print(): Promise<void> {
    const program = (window as Window & { erpDesktop?: Program }).erpDesktop;
    if (!program) return window.print();
    const failed = 'Não foi possível imprimir o cupom.';
    const result = await program.printReceipt().catch(() => ({ ok: false, message: failed }));
    if (!result.ok) this.toasts.error(result.message ?? failed);
  }
}

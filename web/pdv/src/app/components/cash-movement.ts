import { ChangeDetectionStrategy, Component, inject, input, output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { CashWrites } from '../services/cash-writes.store';
import { UI } from '@erp/comum/ui';
import { Unconfirmed } from './unconfirmed';

@Component({
  selector: 'app-cash-movement',
  imports: [UI, FormsModule, Unconfirmed],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<form class="stack" (ngSubmit)="save()">
    <p class="soft">
      {{
        kind() === 'supply'
          ? 'Dinheiro que entra na gaveta, como troco.'
          : 'Dinheiro que sai da gaveta, como um depósito no cofre.'
      }}
    </p>
    <ui-field label="Valor"><ui-money testId="valor-movimento" [(value)]="amount" /></ui-field>
    <ui-field label="Motivo"><input name="reason" maxlength="500" [(ngModel)]="reason" /></ui-field>
    @if (cash.unconfirmed()) {
      <app-unconfirmed [busy]="cash.busy()" (check)="recheck()" />
    }
    <button
      uiButton
      [busy]="cash.busy()"
      [disabled]="!amount() || !reason().trim() || !!cash.unconfirmed()"
    >
      {{ kind() === 'supply' ? 'Registrar suprimento' : 'Registrar sangria' }}
    </button>
  </form>`,
})
export class CashMovement {
  /** Nulo: o caixa abre junto com o lançamento. */
  readonly sessionId = input.required<number | null>();
  readonly kind = input.required<'supply' | 'withdrawal'>();
  readonly saved = output<void>();
  protected readonly cash = inject(CashWrites);
  protected readonly amount = signal<number | null>(null);
  protected readonly reason = signal('');

  protected async save(): Promise<void> {
    const ok = await this.cash.move(
      this.kind(),
      this.sessionId(),
      this.amount()!,
      this.reason().trim(),
    );
    if (ok) this.saved.emit();
  }

  protected async recheck(): Promise<void> {
    if (await this.cash.recheck()) this.saved.emit();
  }
}

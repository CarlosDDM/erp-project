import { ChangeDetectionStrategy, Component, inject, input, output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { CashRegisterService } from '../services/cash-register.service';
import { Session } from '../../../core/session';
import { createTask } from '../../../core/task';
import { UI } from '../../../ui';

@Component({
  selector: 'app-cash-movement',
  imports: [UI, FormsModule],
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
    <button uiButton [busy]="task.busy()" [disabled]="!amount() || !reason().trim()">
      {{ kind() === 'supply' ? 'Registrar suprimento' : 'Registrar sangria' }}
    </button>
  </form>`,
})
export class CashMovement {
  readonly sessionId = input.required<number>();
  readonly kind = input.required<'supply' | 'withdrawal'>();
  readonly saved = output<void>();
  private readonly cashRegisterService = inject(CashRegisterService);
  private readonly session = inject(Session);
  protected readonly task = createTask();
  protected readonly amount = signal<number | null>(null);
  protected readonly reason = signal('');

  protected async save(): Promise<void> {
    const supply = this.kind() === 'supply';
    const options = {
      path: { id: this.sessionId() },
      body: {
        userId: this.session.current.userId,
        amount: this.amount()!,
        reason: this.reason().trim(),
      },
    };
    const ok = await this.task.run(
      () =>
        supply
          ? this.cashRegisterService.supply(options.path.id, options.body)
          : this.cashRegisterService.withdraw(options.path.id, options.body),
      supply ? 'Suprimento registrado.' : 'Sangria registrada.',
    );
    if (ok) this.saved.emit();
  }
}

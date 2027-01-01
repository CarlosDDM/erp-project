import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { Schema } from '../../../core/api/api';
import { Unconfirmed } from '../components/unconfirmed';
import { CashWrites } from '../services/cash-writes.store';
import { FORMATS } from '../../../core/format';
import { Session } from '../../../core/session';
import { ClosingTable, differenceText } from '../../../shared/sales/closing-table';
import { PAYMENT_METHODS, PaymentMethod } from '../../../shared/sales/payment-methods';
import { UI } from '../../../ui';
import { Confirm } from '../../../ui/confirm';
import { Register } from '../services/register.store';

/** Fechamento cego: o operador conta primeiro e só depois vê o esperado. */
@Component({
  selector: 'app-close-register',
  imports: [UI, FORMATS, FormsModule, ClosingTable, Unconfirmed],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<ui-panel box>
    @if (closed(); as s) {
      <ui-page-header title="Caixa fechado" [text]="result()" /><app-closing-table [session]="s" />
      <div class="row">
        <button uiButton type="button" (click)="leave()">Trocar operador</button
        ><button uiButton kind="secondary" type="button" (click)="again()">Abrir novo caixa</button>
      </div>
    } @else if (register.here(); as s) {
      <ui-page-header
        title="Fechar o caixa"
        text="Conte o que há na gaveta e confira os comprovantes. A comparação aparece depois."
      />
      <form class="stack" (ngSubmit)="close(s.id)">
        <div class="grid">
          @for (m of methods; track m) {
            <ui-field [label]="m | label"
              ><ui-money
                [testId]="'contado-' + m"
                [value]="counted()[m] ?? null"
                (valueChange)="set(m, $event)"
            /></ui-field>
          }
        </div>
        <ui-field label="Observação (opcional)"
          ><input name="note" maxlength="500" [(ngModel)]="note"
        /></ui-field>
        @if (cash.unconfirmed()) {
          <app-unconfirmed [busy]="cash.busy()" (check)="cash.recheck()" />
        }
        <div class="row">
          <button uiButton [busy]="cash.busy()" [disabled]="!!cash.unconfirmed()">
            Fechar caixa
          </button>
        </div>
      </form>
    }
  </ui-panel>`,
  styles: `
    app-closing-table {
      display: block;
      margin-bottom: 16px;
    }
    :host {
      display: block;
      padding: 32px 24px;
    }
    ui-panel {
      max-width: 800px;
      margin: auto;
    }
  `,
})
export class CloseRegister {
  protected readonly cash = inject(CashWrites);
  private readonly session = inject(Session);
  private readonly router = inject(Router);
  private readonly confirm = inject(Confirm);
  protected readonly register = inject(Register);
  protected readonly methods = PAYMENT_METHODS;
  protected readonly counted = signal<Partial<Record<PaymentMethod, number | null>>>({});
  protected readonly note = signal('');
  protected readonly closed = signal<Schema['CashSessionResponse'] | null>(null);
  protected readonly result = computed(() => differenceText(this.closed()?.totalDifference ?? 0));

  protected set(method: PaymentMethod, value: number | null): void {
    this.counted.update((c) => ({ ...c, [method]: value }));
  }

  protected async close(id: number): Promise<void> {
    if (
      !(await this.confirm.ask({
        title: 'Fechar o caixa?',
        text: 'Depois de fechado, ele não pode ser reaberto.',
        action: 'Fechar caixa',
      }))
    )
      return;
    const counted = this.methods.map((method) => ({ method, amount: this.counted()[method] ?? 0 }));
    await this.cash.close(
      id,
      { userId: this.session.current.userId, counted, note: this.note().trim() || null },
      (session) => this.closed.set(session),
    );
  }

  protected again(): void {
    this.register.state.reload();
    void this.router.navigateByUrl('/');
  }
  protected leave(): void {
    this.session.leave();
    void this.router.navigateByUrl('/entrar');
  }
}

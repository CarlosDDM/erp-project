import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { CashWrites } from '../services/cash-writes.store';
import { FORMATS } from '@erp/comum/core/format';
import { Session } from '@erp/comum/core/session';
import { UI } from '@erp/comum/ui';
import { Register } from '../services/register.store';
import { Unconfirmed } from './unconfirmed';

@Component({
  selector: 'app-open-register',
  imports: [UI, FORMATS, Unconfirmed],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<ui-panel box>
    @if (register.open(); as other) {
      <h1>Seu caixa está aberto em {{ other.companyName }}</h1>
      <p>Feche esse caixa antes de abrir outro, ou continue a vender lá.</p>
      <button uiButton type="button" (click)="go(other.companyId, other.companyName)">
        Continuar em {{ other.companyName }}
      </button>
    } @else {
      <h1>Abrir o caixa</h1>
      <p>Conte o dinheiro da gaveta. Ele será o ponto de partida na hora de fechar.</p>
      <form class="stack" (submit)="$event.preventDefault(); open()">
        <ui-field label="Dinheiro na gaveta"
          ><ui-money testId="abertura" [(value)]="amount"
        /></ui-field>
        @if (cash.unconfirmed()) {
          <app-unconfirmed [busy]="cash.busy()" (check)="recheck()" />
        }
        <button uiButton [busy]="cash.busy()" [disabled]="!!cash.unconfirmed()">
          Abrir caixa com {{ amount() ?? 0 | money }}
        </button>
      </form>
    }
  </ui-panel>`,
  styles: `
    :host {
      display: grid;
      place-items: center;
      height: 100%;
      padding: 24px;
    }
    ui-panel {
      width: min(480px, 100%);
      padding: 28px;
    }
    h1,
    p {
      margin-bottom: 12px;
    }
    ui-money {
      font-size: 24px;
    }
  `,
})
export class OpenRegister {
  protected readonly cash = inject(CashWrites);
  private readonly session = inject(Session);
  protected readonly register = inject(Register);
  protected readonly amount = signal<number | null>(null);

  protected async open(): Promise<void> {
    const { companyId, userId } = this.session.current;
    if (await this.cash.open({ companyId, userId, openingAmount: this.amount() ?? 0 }))
      this.register.state.reload();
  }

  protected async recheck(): Promise<void> {
    if (await this.cash.recheck()) this.register.state.reload();
  }

  protected go(companyId: number, companyName: string): void {
    this.session.enter({ ...this.session.current, companyId, companyName });
  }
}

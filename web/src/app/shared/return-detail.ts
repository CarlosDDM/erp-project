import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
  output,
  signal,
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Api } from '../core/api/api';
import { FORMATS } from '../core/format';
import { load } from '../core/load';
import { Session } from '../core/session';
import { createTask } from '../core/task';
import { UI } from '../ui';
import { Confirm } from '../ui/confirm';
import { PAYMENT_METHODS, PaymentMethod } from './payment-methods';

/** Uma devolução: itens, aprovação com reembolso e cancelamento. */
@Component({
  selector: 'app-return-detail',
  imports: [UI, FORMATS, FormsModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<ui-load [of]="detail"
    ><div class="stack">
      @if (detail.data(); as d) {
        <p class="soft">
          Venda {{ d.orderId }}, {{ d.companyName }}. Registrada por {{ d.userName }} em
          {{ d.createdAt | when }}.
          @if (d.reason) {
            Motivo: {{ d.reason }}.
          }
        </p>
        <div class="scroll">
          <table>
            <thead>
              <tr>
                <th>Produto</th>
                <th class="num">Qtd.</th>
                <th>Estoque</th>
                <th class="num">Reembolso</th>
                <th>Situação</th>
              </tr>
            </thead>
            <tbody>
              @for (i of d.items; track i.id) {
                <tr>
                  <td>{{ i.productName }}</td>
                  <td class="num">{{ i.quantity | qty }}</td>
                  <td>{{ i.returnToStock ? 'Volta' : 'Não volta' }}</td>
                  <td class="num">{{ i.refundAmount | money }}</td>
                  <td><ui-badge [value]="i.status" /></td>
                </tr>
              }
            </tbody>
          </table>
        </div>
        @if (pending() > 0) {
          <div class="row end">
            <ui-field label="Reembolsar em"
              ><select [(ngModel)]="method">
                @for (m of methods; track m) {
                  <option [ngValue]="m">{{ m | label }}</option>
                }
              </select></ui-field
            >
            <button uiButton kind="secondary" type="button" [busy]="task.busy()" (click)="cancel()">
              Cancelar devolução
            </button>
            <button uiButton type="button" [busy]="task.busy()" (click)="approve()">
              Aprovar e reembolsar {{ pending() | money }}
            </button>
          </div>
          <p class="soft">
            O reembolso sai do seu caixa, que precisa estar aberto em {{ d.companyName }}.
          </p>
        }
      }
    </div></ui-load
  >`,
  styles: '.row { align-items: flex-end; }',
})
export class ReturnDetail {
  readonly id = input.required<number>();
  readonly changed = output<void>();
  private readonly api = inject(Api);
  private readonly session = inject(Session);
  private readonly confirm = inject(Confirm);
  protected readonly task = createTask();
  protected readonly methods = PAYMENT_METHODS;
  protected readonly method = signal<PaymentMethod>('Cash');
  protected readonly detail = load(
    () => this.id(),
    (id) => this.api.get('/api/Devolution/{id}', { path: { id } }),
  );
  protected readonly pending = computed(() =>
    (this.detail.data()?.items ?? [])
      .filter((i) => i.status === 'Pending')
      .reduce((sum, i) => sum + i.refundAmount, 0),
  );

  protected async approve(): Promise<void> {
    const ok = await this.task.run(
      () =>
        this.api.patch('/api/Devolution/{id}/approve', {
          path: { id: this.id() },
          body: { userId: this.session.current.userId, refundMethod: this.method() },
        }),
      'Devolução aprovada e reembolsada.',
    );
    if (ok) this.refresh();
  }

  protected async cancel(): Promise<void> {
    if (
      !(await this.confirm.ask({
        title: 'Cancelar a devolução?',
        text: 'Nada será reembolsado e o estoque não muda.',
        action: 'Cancelar devolução',
        danger: true,
      }))
    )
      return;
    if (
      await this.task.run(
        () => this.api.patch('/api/Devolution/{id}/cancel', { path: { id: this.id() }, body: {} }),
        'Devolução cancelada.',
      )
    )
      this.refresh();
  }

  private refresh(): void {
    this.detail.reload();
    this.changed.emit();
  }
}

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
import { ReturnsService } from './returns.service';
import { FORMATS } from '../../core/format';
import { load } from '../../core/load';
import { Session } from '../../core/session';
import { createTask } from '../../core/task';
import { lineName } from '../catalog/packaging';
import { UI } from '../../ui';
import { Confirm } from '../../ui/confirm';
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
        <div class="box">
          <table class="list">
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
                  <th class="m-title">{{ name(i) }}</th>
                  <td class="num" data-label="Quantidade">
                    {{ i.quantity | qty }}{{ i.packagingName ? ' un.' : '' }}
                  </td>
                  <td data-label="Estoque">{{ i.returnToStock ? 'Volta' : 'Não volta' }}</td>
                  <td class="num m-value">{{ i.refundAmount | money }}</td>
                  <td class="m-tag">
                    <ui-badge
                      [value]="i.status"
                      [text]="i.status === 'Approved' ? 'Aprovada' : undefined"
                    />
                  </td>
                </tr>
              }
            </tbody>
          </table>
        </div>
        @if (pending() > 0) {
          <div class="row end">
            <ui-field label="Reembolsar em"
              ><select [ngModel]="refundMethod()" (ngModelChange)="method.set($event)">
                @if (d.channelName) {
                  <option [ngValue]="null">Já reembolsado no canal, sem caixa</option>
                }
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
            @if (refundMethod() === null) {
              Venda do canal {{ d.channelName }}: nenhum caixa muda. Devolva o dinheiro pelo canal.
            } @else {
              O reembolso sai do seu caixa em {{ d.companyName }}.
            }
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
  private readonly returnsService = inject(ReturnsService);
  private readonly session = inject(Session);
  private readonly confirm = inject(Confirm);
  protected readonly task = createTask();
  protected readonly name = lineName;
  protected readonly methods = PAYMENT_METHODS;
  /** Indefinido enquanto a pessoa não escolhe: vale o padrão da venda. */
  protected readonly method = signal<PaymentMethod | null | undefined>(undefined);
  protected readonly refundMethod = computed(() => {
    const chosen = this.method();
    if (chosen !== undefined) return chosen;
    return this.detail.data()?.channelName ? null : 'Cash';
  });
  protected readonly detail = load(
    () => this.id(),
    (id) => this.returnsService.find(id),
  );
  protected readonly pending = computed(() =>
    (this.detail.data()?.items ?? [])
      .filter((i) => i.status === 'Pending')
      .reduce((sum, i) => sum + i.refundAmount, 0),
  );

  protected async approve(): Promise<void> {
    const ok = await this.task.run(
      () =>
        this.returnsService.approve(this.id(), {
          userId: this.session.current.userId,
          refundMethod: this.refundMethod(),
        }),
      this.refundMethod() === null ? 'Devolução aprovada.' : 'Devolução aprovada e reembolsada.',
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
      await this.task.run(() => this.returnsService.cancel(this.id(), {}), 'Devolução cancelada.')
    )
      this.refresh();
  }

  private refresh(): void {
    this.detail.reload();
    this.changed.emit();
  }
}

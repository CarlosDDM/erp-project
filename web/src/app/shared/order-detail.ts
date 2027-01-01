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
import { forkJoin, of, switchMap } from 'rxjs';
import { Api, Schema } from '../core/api/api';
import { FORMATS } from '../core/format';
import { load } from '../core/load';
import { Session } from '../core/session';
import { createTask } from '../core/task';
import { UI } from '../ui';
import { Confirm } from '../ui/confirm';
import { ReturnDetail } from './return-detail';

interface ReturnLine {
  item: Schema['OrderItemResponse'];
  left: number;
  quantity: number | null;
  restock: boolean;
}

/** Uma venda: itens, pagamentos, devoluções, cancelamento e registro de devolução. */
@Component({
  selector: 'app-order-detail',
  imports: [UI, FORMATS, FormsModule, ReturnDetail],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<ui-load [of]="order"
    ><div class="stack">
      @if (order.data(); as o) {
        <div class="row">
          <ui-badge [value]="o.status" /><span class="soft"
            >{{ o.companyName }}, {{ o.userName }}, {{ o.paidAt ?? o.createdAt | when }}</span
          >
        </div>
        @if (o.cancelReason) {
          <p>Motivo do cancelamento: {{ o.cancelReason }}</p>
        }
        <div class="scroll">
          <table>
            <thead>
              <tr>
                <th>Produto</th>
                <th class="num">Qtd.</th>
                <th class="num">Preço</th>
                <th class="num">Desconto</th>
                <th class="num">Total</th>
              </tr>
            </thead>
            <tbody>
              @for (i of o.items; track i.id) {
                <tr>
                  <td>{{ i.productName }}</td>
                  <td class="num">{{ i.quantity | qty }}</td>
                  <td class="num">{{ i.unitPrice | money }}</td>
                  <td class="num">{{ i.discount | money }}</td>
                  <td class="num">{{ i.total | money }}</td>
                </tr>
              }
              <tr class="total">
                <td colspan="4">Total</td>
                <td class="num">{{ o.amount | money }}</td>
              </tr>
            </tbody>
          </table>
        </div>
        @if (o.payments.length) {
          <ul>
            @for (p of o.payments; track p.id) {
              <li>
                <span>{{ p.method | label }}</span
                ><b>{{ p.receivedAmount | money }}</b>
              </li>
            }
            @if (o.change) {
              <li>
                <span>Troco</span><b>{{ o.change | money }}</b>
              </li>
            }
          </ul>
        }

        @for (r of returns.data() ?? []; track r.id) {
          <section>
            <h3>Devolução {{ r.id }}</h3>
            <app-return-detail [id]="r.id" (changed)="refresh()" />
          </section>
        }

        @if (returning()) {
          <form class="stack panel" (ngSubmit)="register()">
            <h3>O que está voltando?</h3>
            @for (l of lines(); track l.item.id) {
              <div class="line">
                <span
                  >{{ l.item.productName }}<small class="soft"> até {{ l.left | qty }}</small></span
                >
                <ui-number
                  [label]="'Quantidade de ' + l.item.productName"
                  [value]="l.quantity"
                  (valueChange)="edit(l, { quantity: $event })"
                />
                <label class="check"
                  ><input
                    type="checkbox"
                    [name]="'r' + l.item.id"
                    [checked]="l.restock"
                    (change)="edit(l, { restock: !l.restock })"
                  />
                  Volta ao estoque</label
                >
              </div>
            }
            <ui-field label="Motivo"
              ><input name="reason" maxlength="500" [(ngModel)]="reason"
            /></ui-field>
            <div class="row end">
              <button uiButton kind="secondary" type="button" (click)="returning.set(false)">
                Voltar
              </button>
              <button uiButton [busy]="task.busy()" [disabled]="!chosen().length">
                Registrar devolução
              </button>
            </div>
          </form>
        } @else if (o.status !== 'Canceled') {
          <div class="row end">
            @if (o.status === 'Approved' && canReturn()) {
              <button uiButton kind="secondary" type="button" (click)="startReturn()">
                Devolver itens
              </button>
            }
            @if (!(returns.data() ?? []).length) {
              <button uiButton kind="danger" type="button" [busy]="task.busy()" (click)="cancel()">
                Cancelar venda
              </button>
            }
          </div>
        }
      }
    </div></ui-load
  >`,
  styles: `
    ul {
      margin: 0;
      padding: 0;
      list-style: none;
    }
    li {
      display: flex;
      justify-content: space-between;
      padding: 4px 0;
    }
    .panel {
      padding: 16px;
      background: var(--shelf);
      border-radius: 4px;
    }
    .line {
      display: grid;
      grid-template-columns: 1fr 110px auto;
      align-items: center;
      gap: 12px;
    }
    @media (max-width: 560px) {
      .line {
        grid-template-columns: 1fr 110px;
      }
      .line .check {
        grid-column: 1 / -1;
      }
    }
  `,
})
export class OrderDetail {
  readonly id = input.required<number>();
  readonly changed = output<void>();
  private readonly api = inject(Api);
  private readonly session = inject(Session);
  private readonly confirm = inject(Confirm);
  protected readonly task = createTask();
  protected readonly returning = signal(false);
  protected readonly reason = signal('');
  protected readonly lines = signal<ReturnLine[]>([]);
  protected readonly chosen = computed(() => this.lines().filter((l) => (l.quantity ?? 0) > 0));

  protected readonly order = load(
    () => this.id(),
    (id) => this.api.get('/api/Order/{id}', { path: { id } }),
  );
  protected readonly returns = load(
    () => this.id(),
    (id) =>
      this.api
        .get('/api/Devolution', { query: { OrderId: id, PageSize: 100 } })
        .pipe(
          switchMap((page) =>
            page.items.length
              ? forkJoin(
                  page.items.map((d) =>
                    this.api.get('/api/Devolution/{id}', { path: { id: d.id } }),
                  ),
                )
              : of([]),
          ),
        ),
  );

  private readonly left = computed(() => {
    const returned = new Map<number, number>();
    for (const item of (this.returns.data() ?? []).flatMap((r) => r.items))
      if (item.status !== 'Canceled')
        returned.set(item.orderItemId, (returned.get(item.orderItemId) ?? 0) + item.quantity);

    return (this.order.data()?.items ?? [])
      .map((item) => ({
        item,
        left: Number((item.quantity - (returned.get(item.id) ?? 0)).toFixed(3)),
      }))
      .filter((l) => l.left > 0);
  });
  protected readonly canReturn = computed(
    () => this.returns.data() !== undefined && this.left().length > 0,
  );

  protected startReturn(): void {
    this.lines.set(this.left().map((l) => ({ ...l, quantity: null, restock: true })));
    this.reason.set('');
    this.returning.set(true);
  }

  protected edit(line: ReturnLine, change: Partial<ReturnLine>): void {
    this.lines.update((list) =>
      list.map((l) => (l.item.id === line.item.id ? { ...l, ...change } : l)),
    );
  }

  protected async register(): Promise<void> {
    const ok = await this.task.run(
      () =>
        this.api.post('/api/Devolution', {
          body: {
            orderId: this.id(),
            companyId: this.order.data()!.companyId,
            userId: this.session.current.userId,
            reason: this.reason().trim() || null,
            items: this.chosen().map((l) => ({
              orderItemId: l.item.id,
              quantity: l.quantity!,
              returnToStock: l.restock,
            })),
          },
        }),
      'Devolução registrada. Aprove para reembolsar.',
    );
    if (ok) {
      this.returning.set(false);
      this.refresh();
    }
  }

  protected async cancel(): Promise<void> {
    const paid = this.order.data()!.status === 'Approved';
    const reason = await this.confirm.ask({
      title: `Cancelar a venda ${this.id()}?`,
      action: 'Cancelar venda',
      danger: true,
      reason: 'Motivo do cancelamento',
      text: paid
        ? 'Os itens voltam ao estoque e o valor pago sai do seu caixa.'
        : 'A venda ainda não foi paga, então estoque e caixa não mudam.',
    });
    if (!reason) return;
    const body = { userId: this.session.current.userId, reason };
    if (
      await this.task.run(
        () => this.api.post('/api/Order/{id}/cancel', { path: { id: this.id() }, body }),
        'Venda cancelada.',
      )
    )
      this.refresh();
  }

  protected refresh(): void {
    this.order.reload();
    this.returns.reload();
    this.changed.emit();
  }
}

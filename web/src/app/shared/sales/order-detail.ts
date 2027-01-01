import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
  output,
  signal,
} from '@angular/core';
import { forkJoin, of, switchMap } from 'rxjs';
import { PAGE_SIZE, allPages } from '../../core/all-pages';
import { FORMATS } from '../../core/format';
import { load } from '../../core/load';
import { Session } from '../../core/session';
import { createTask } from '../../core/task';
import { lineName, packagesOf } from '../catalog/packaging';
import { UI } from '../../ui';
import { Confirm } from '../../ui/confirm';
import { OrdersService } from './orders.service';
import { ReturnDetail } from './return-detail';
import { ReturnForm, Returnable } from './return-form';
import { ReturnsService } from './returns.service';

/** Uma venda: itens, pagamentos, devoluções e cancelamento. */
@Component({
  selector: 'app-order-detail',
  imports: [UI, FORMATS, ReturnDetail, ReturnForm],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<ui-load [of]="order"
    ><div class="stack">
      @if (order.data(); as o) {
        <div class="row">
          <ui-badge [value]="o.status" /><span class="soft"
            >{{ o.companyName }}, {{ o.userName }}, {{ o.paidAt ?? o.createdAt | when }}</span
          >
        </div>
        @if (o.channelName) {
          <p>Venda do canal {{ o.channelName }}: não passou por caixa.</p>
        }
        @if (o.cancelReason) {
          <p>Motivo do cancelamento: {{ o.cancelReason }}</p>
        }
        <div class="box">
          <table class="list">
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
                  <th class="m-title">
                    {{ name(i) }}
                    @if (i.packagingName) {
                      <small class="soft">{{ i.quantity | qty }} unidades</small>
                    }
                  </th>
                  <td class="num" data-label="Quantidade">{{ packages(i) | qty }}</td>
                  <td class="num" data-label="Preço">{{ i.unitPrice | money }}</td>
                  <td class="num" data-label="Desconto">{{ i.discount | money }}</td>
                  <td class="num m-value">{{ i.total | money }}</td>
                </tr>
              }
              <tr class="total">
                <th colspan="4" class="m-title">Total</th>
                <td class="num m-value">{{ o.amount | money }}</td>
              </tr>
            </tbody>
          </table>
        </div>
        @if (o.payments.length) {
          <ul>
            @for (p of o.payments; track p.id) {
              <li>
                <span>{{ p.method | label }}</span><b>{{ p.receivedAmount | money }}</b>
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
          <app-return-form
            [orderId]="o.id"
            [companyId]="o.companyId"
            [items]="returnable()"
            (registered)="returning.set(false); refresh()"
            (canceled)="returning.set(false)"
          />
        } @else if (o.status !== 'Canceled') {
          <div class="row end">
            @if (o.status === 'Approved' && canReturn()) {
              <button uiButton kind="secondary" type="button" (click)="returning.set(true)">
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
  styles:
    'ul { margin: 0; padding: 0; list-style: none; } li { display: flex; justify-content: space-between; padding: 4px 0; }',
})
export class OrderDetail {
  readonly id = input.required<number>();
  readonly changed = output<void>();
  private readonly ordersService = inject(OrdersService);
  private readonly returnsService = inject(ReturnsService);
  private readonly session = inject(Session);
  private readonly confirm = inject(Confirm);
  protected readonly task = createTask();
  protected readonly name = lineName;
  protected readonly packages = packagesOf;
  protected readonly returning = signal(false);

  protected readonly order = load(
    () => this.id(),
    (id) => this.ordersService.find(id),
  );
  protected readonly returns = load(
    () => this.id(),
    (id) =>
      allPages((Page) => this.returnsService.list({ OrderId: id, Page, PageSize: PAGE_SIZE })).pipe(
        switchMap((list) =>
          list.length ? forkJoin(list.map((d) => this.returnsService.find(d.id))) : of([]),
        ),
      ),
  );

  /** O que ainda não foi devolvido; devoluções pendentes também reservam quantidade. */
  protected readonly returnable = computed<Returnable[]>(() => {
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
    () => this.returns.data() !== undefined && this.returnable().length > 0,
  );

  protected async cancel(): Promise<void> {
    const paid = this.order.data()!.status === 'Approved';
    const channel = !!this.order.data()!.channelName;
    const reason = await this.confirm.ask({
      title: `Cancelar a venda ${this.id()}?`,
      action: 'Cancelar venda',
      danger: true,
      reason: 'Motivo do cancelamento',
      text: !paid
        ? 'A venda ainda não foi paga, então estoque e caixa não mudam.'
        : channel
          ? 'Os itens voltam ao estoque. Nenhum caixa muda: devolva o dinheiro pelo canal.'
          : 'Os itens voltam ao estoque e o valor pago sai do seu caixa.',
    });
    if (!reason) return;
    if (
      await this.task.run(
        () => this.ordersService.cancel(this.id(), { userId: this.session.current.userId, reason }),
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

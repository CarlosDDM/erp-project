import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  linkedSignal,
  signal,
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Api, Schema } from '../core/api/api';
import { lastDays, toInstants } from '../core/dates';
import { FORMATS } from '../core/format';
import { load } from '../core/load';
import { Session } from '../core/session';
import { createTask } from '../core/task';
import { CompanySelect } from '../shared/company-select';
import { Product, ProductSearch } from '../shared/product-search';
import { UI } from '../ui';
import { PeriodFilter } from '../ui/period';
import { Tabs } from '../ui/tabs';

@Component({
  selector: 'app-stock',
  imports: [UI, FORMATS, FormsModule, Tabs, PeriodFilter, CompanySelect, ProductSearch],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<ui-page-header title="Estoque"
      ><button uiButton type="button" (click)="start()">Ajustar estoque</button></ui-page-header
    >
    <ui-tabs [tabs]="tabs" [(active)]="tab" />
    <div class="row filters">
      <ui-field label="Loja"
        ><app-company-select empty="Todas as lojas" [(value)]="company"
      /></ui-field>
      @if (tab() === 'saldo') {
        <ui-field label="Buscar"
          ><input
            name="search"
            maxlength="100"
            placeholder="Nome ou código"
            [ngModel]="search()"
            (change)="search.set($any($event.target).value.trim())" /></ui-field
        ><label class="check"
          ><input type="checkbox" name="only" [(ngModel)]="available" /> Só com saldo</label
        >
      } @else {
        <ui-period [(value)]="period" /><ui-field label="Tipo"
          ><select name="type" [(ngModel)]="type">
            <option [ngValue]="undefined">Todos</option>
            @for (t of types; track t) {
              <option [ngValue]="t">{{ t | label }}</option>
            }
          </select></ui-field
        >
      }
    </div>
    @if (tab() === 'saldo') {
      <ui-load [of]="balances">
        @if (balances.data(); as list) {
          @if (list.items.length) {
            <div class="scroll">
              <table>
                <thead>
                  <tr>
                    <th>Produto</th>
                    <th>Código de barras</th>
                    <th>Loja</th>
                    <th class="num">Saldo</th>
                    <th>Última mudança</th>
                  </tr>
                </thead>
                <tbody>
                  @for (s of list.items; track s.id) {
                    <tr>
                      <td class="strong">{{ s.productName }}</td>
                      <td>{{ s.barcode ?? '–' }}</td>
                      <td>{{ s.companyName }}</td>
                      <td class="num strong" [class.bad]="s.quantity === 0">
                        {{ s.quantity | qty }}
                      </td>
                      <td>{{ s.updatedAt ?? s.createdAt | when }}</td>
                    </tr>
                  }
                </tbody>
              </table>
            </div>
            <ui-pagination [total]="list.totalCount" [size]="size" [(page)]="page" />
          } @else {
            <ui-empty text="Nenhum saldo encontrado. Registre uma compra ou faça um ajuste." />
          }
        }
      </ui-load>
    } @else {
      <ui-load [of]="movements">
        @if (movements.data(); as list) {
          @if (list.items.length) {
            <div class="scroll">
              <table>
                <thead>
                  <tr>
                    <th>Data</th>
                    <th>Produto</th>
                    <th>Loja</th>
                    <th>Tipo</th>
                    <th class="num">Quantidade</th>
                    <th>Quem</th>
                    <th>Origem</th>
                  </tr>
                </thead>
                <tbody>
                  @for (m of list.items; track m.id) {
                    <tr>
                      <td>{{ m.createdAt | when }}</td>
                      <td class="strong">{{ m.productName }}</td>
                      <td>{{ m.companyName }}</td>
                      <td>{{ m.type | label }}</td>
                      <td
                        class="num strong"
                        [class.bad]="m.quantity < 0"
                        [class.good]="m.quantity > 0"
                      >
                        {{ m.quantity > 0 ? '+' : '' }}{{ m.quantity | qty }}
                      </td>
                      <td>{{ m.userName }}</td>
                      <td>{{ origin(m) }}</td>
                    </tr>
                  }
                </tbody>
              </table>
            </div>
            <ui-pagination [total]="list.totalCount" [size]="size" [(page)]="page" />
          } @else {
            <ui-empty text="Nenhuma movimentação neste período." />
          }
        }
      </ui-load>
    }
    @if (adjusting()) {
      <ui-dialog title="Ajustar estoque" [width]="480" (closed)="adjusting.set(false)"
        ><form class="stack" (ngSubmit)="adjust()">
          <p class="soft">O ajuste vale para {{ session.current.companyName }}.</p>
          @if (product(); as p) {
            <p>
              <b>{{ p.name }}</b>
              <button uiButton kind="quiet" type="button" (click)="product.set(null)">
                Trocar
              </button>
            </p>
          } @else {
            <ui-field label="Produto"
              ><app-product-search
                label="Produto do ajuste"
                [showPrice]="false"
                (picked)="product.set($event.product)"
            /></ui-field>
          }
          <div class="row">
            <label class="check"
              ><input type="radio" name="dir" [value]="1" [(ngModel)]="direction" /> Entrada</label
            ><label class="check"
              ><input type="radio" name="dir" [value]="-1" [(ngModel)]="direction" /> Saída</label
            >
          </div>
          <div class="grid">
            <ui-field label="Quantidade"
              ><ui-number testId="ajuste-quantidade" [(value)]="quantity"
            /></ui-field>
            @if (direction() > 0) {
              <ui-field label="Custo por unidade" hint="Informe na contagem inicial."
                ><ui-money testId="ajuste-custo" [(value)]="cost"
              /></ui-field>
            }
          </div>
          <ui-field label="Motivo"
            ><input name="reason" maxlength="500" [(ngModel)]="reason" /></ui-field
          ><button
            uiButton
            [busy]="task.busy()"
            [disabled]="!product() || !(quantity()! > 0) || !reason().trim()"
          >
            Salvar ajuste
          </button>
        </form></ui-dialog
      >
    }`,
  styles: '.filters { align-items: flex-end; margin-bottom: 20px; }',
})
export class Stock {
  private readonly api = inject(Api);
  protected readonly session = inject(Session);
  protected readonly task = createTask();
  protected readonly size = 20;
  protected readonly tabs = [
    { id: 'saldo', label: 'Saldo' },
    { id: 'historico', label: 'Movimentações' },
  ];
  protected readonly types: Schema['StockMovementType'][] = [
    'Purchase',
    'Sale',
    'Devolution',
    'Adjustment',
    'TransferIn',
    'TransferOut',
    'SaleCancellation',
  ];
  protected readonly tab = signal('saldo');
  protected readonly company = signal<number | null>(this.session.current.companyId);
  protected readonly search = signal('');
  protected readonly available = signal(false);
  protected readonly period = signal(lastDays(30));
  protected readonly type = signal<Schema['StockMovementType'] | undefined>(undefined);
  protected readonly page = linkedSignal(() => {
    this.tab();
    this.company();
    this.search();
    this.available();
    this.period();
    this.type();
    return 1;
  });
  private readonly base = computed(() => ({
    CompanyId: this.company() ?? undefined,
    Page: this.page(),
    PageSize: this.size,
  }));

  protected readonly balances = load(
    () =>
      this.tab() === 'saldo'
        ? { ...this.base(), Search: this.search(), OnlyAvailable: this.available() }
        : undefined,
    (query) => this.api.get('/api/Stock', { query }),
  );
  protected readonly movements = load(
    () =>
      this.tab() === 'historico'
        ? { ...this.base(), Type: this.type(), ...toInstants(this.period()) }
        : undefined,
    (query) => this.api.get('/api/Stock/movements', { query }),
  );

  protected readonly adjusting = signal(false);
  protected readonly product = signal<Product | null>(null);
  protected readonly direction = signal<1 | -1>(1);
  protected readonly quantity = signal<number | null>(null);
  protected readonly cost = signal<number | null>(null);
  protected readonly reason = signal('');

  protected start(): void {
    this.product.set(null);
    this.direction.set(1);
    this.quantity.set(null);
    this.cost.set(null);
    this.reason.set('');
    this.adjusting.set(true);
  }

  protected async adjust(): Promise<void> {
    const { companyId, userId } = this.session.current;
    const body = {
      companyId,
      userId,
      productId: this.product()!.id,
      quantity: this.quantity()! * this.direction(),
      reason: this.reason().trim(),
      unitCost: this.direction() > 0 ? this.cost() : null,
    };
    if (
      await this.task.run(
        () => this.api.post('/api/Stock/adjustments', { body }),
        'Estoque ajustado.',
      )
    ) {
      this.adjusting.set(false);
      this.balances.reload();
      this.movements.reload();
    }
  }

  protected origin(m: Schema['StockMovementResponse']): string {
    if (m.orderId) return `Venda ${m.orderId}`;
    if (m.devolutionId) return `Devolução ${m.devolutionId}`;
    if (m.transferId) return `Transferência ${m.transferId}`;
    if (m.purchasingId) return `Compra ${m.purchasingId}`;
    return m.reason ?? '';
  }
}

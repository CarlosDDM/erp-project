import {
  ChangeDetectionStrategy,
  Component,
  Injector,
  afterNextRender,
  computed,
  inject,
  signal,
  viewChild,
} from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { Api, ApiError, Schema } from '../core/api/api';
import { FORMATS } from '../core/format';
import { load, messageOf } from '../core/load';
import { Session } from '../core/session';
import { Toasts } from '../core/toasts';
import { PickedProduct, Product, ProductSearch } from '../shared/product-search';
import { UI } from '../ui';
import { Confirm } from '../ui/confirm';
import { Payment } from './payment';
import { Receipt } from './receipt';
import { TotalTag } from './total-tag';

type Order = Schema['OrderResponse'];
type Item = Schema['OrderItemResponse'];
const KEY = 'erp.venda';

@Component({
  selector: 'app-sale',
  imports: [UI, FORMATS, ProductSearch, Payment, Receipt, TotalTag],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { '(document:keydown)': 'shortcut($event)' },
  template: ` <section class="items">
      <app-product-search
        [companyId]="session.current.companyId"
        label="Produto"
        placeholder="Leia o código, digite o nome ou 3*código"
        (picked)="picked($event)"
      />
      @if (items().length) {
        <div class="scroll list">
          <table>
            <thead>
              <tr>
                <th>Produto</th>
                <th class="num">Quantidade</th>
                <th class="num">Preço</th>
                <th class="num">Total</th>
                <th><span class="soft">Ações</span></th>
              </tr>
            </thead>
            <tbody>
              @for (i of items(); track i.id) {
                <tr [class.last]="i.productId === last()">
                  <td class="strong">
                    {{ i.productName }}
                    @if (i.discount) {
                      <div class="soft">Desconto de {{ i.discount | money }}</div>
                    }
                  </td>
                  <td class="num">{{ i.quantity | qty }}</td>
                  <td class="num">{{ i.unitPrice | money }}</td>
                  <td class="num strong">{{ i.total | money }}</td>
                  <td class="num">
                    <button
                      uiButton
                      kind="quiet"
                      type="button"
                      [attr.aria-label]="'Alterar ' + i.productName"
                      (click)="edit(i)"
                    >
                      Alterar
                    </button>
                    <button
                      uiButton
                      kind="quiet"
                      type="button"
                      [attr.aria-label]="'Remover ' + i.productName"
                      (click)="remove(i)"
                    >
                      Remover
                    </button>
                  </td>
                </tr>
              }
            </tbody>
          </table>
        </div>
      } @else {
        <div class="start">
          <h1>Caixa livre</h1>
          <p>Leia o primeiro produto para começar a venda.</p>
        </div>
      }
    </section>
    <aside>
      <app-total-tag [value]="order()?.amount ?? 0" />
      <dl>
        <div>
          <dt>Itens</dt>
          <dd data-testid="itens">{{ items().length }}</dd>
        </div>
        @if (discount()) {
          <div>
            <dt>Descontos</dt>
            <dd>{{ discount() | money }}</dd>
          </div>
        }
      </dl>
      <button
        uiButton
        type="button"
        class="pay"
        data-testid="receber"
        [disabled]="!items().length || pending() > 0"
        (click)="paying.set(true)"
      >
        Receber <kbd>F4</kbd>
      </button>
      <button uiButton kind="secondary" type="button" [disabled]="!items().length" (click)="hold()">
        Deixar em espera <kbd>F8</kbd>
      </button>
      @if (waiting().length) {
        <button uiButton kind="secondary" type="button" (click)="choosing.set(true)">
          Vendas em espera ({{ waiting().length }})
        </button>
      }
      <button uiButton kind="quiet" type="button" [disabled]="!order()" (click)="discard()">
        Cancelar esta venda
      </button>
      <p class="soft hint"><kbd>F2</kbd> volta para o campo do produto</p>
    </aside>

    @if (weighing(); as p) {
      <ui-dialog [title]="p.name" [width]="400" (closed)="weighing.set(null); focus()"
        ><form class="stack" (submit)="$event.preventDefault(); weigh(p)">
          <ui-field [label]="p.type === 'Kg' ? 'Peso em quilos' : 'Volume em litros'"
            ><ui-number testId="peso" [(value)]="amount"
          /></ui-field>
          <button uiButton [disabled]="!(amount()! > 0)">Adicionar</button>
        </form></ui-dialog
      >
    }
    @if (editing(); as i) {
      <ui-dialog [title]="i.productName" [width]="400" (closed)="editing.set(null); focus()"
        ><form class="stack" (submit)="$event.preventDefault(); change(i)">
          <ui-field label="Quantidade"
            ><ui-number testId="quantidade" [(value)]="amount" /></ui-field
          ><ui-field label="Desconto no item"
            ><ui-money testId="desconto" [(value)]="off"
          /></ui-field>
          <button uiButton [disabled]="!(amount()! > 0)">Salvar item</button>
        </form></ui-dialog
      >
    }
    @if (choosing()) {
      <ui-dialog title="Vendas em espera" (closed)="choosing.set(false); focus()"
        ><ul>
          @for (w of waiting(); track w.id) {
            <li>
              <span
                >Venda {{ w.id }}<small class="soft"> {{ w.createdAt | when }}</small></span
              ><b>{{ w.amount | money }}</b>
              <button uiButton kind="secondary" type="button" (click)="resume(w.id)">
                Retomar
              </button>
            </li>
          }
        </ul></ui-dialog
      >
    }
    @if (paying() && order(); as o) {
      <ui-dialog title="Receber" [width]="480" (closed)="paying.set(false); focus()"
        ><app-payment [order]="o" (paid)="finished($event)"
      /></ui-dialog>
    }
    @if (done(); as o) {
      <ui-dialog title="Venda concluída" [width]="440" (closed)="next()"
        ><div class="stack">
          <app-total-tag
            [value]="o.change"
            [label]="o.change ? 'Entregue de troco' : 'Sem troco'"
          />
          <app-receipt [order]="o" />
          <div class="row end">
            <button uiButton kind="secondary" type="button" (click)="print()">Imprimir</button
            ><button uiButton type="button" data-testid="nova-venda" (click)="next()">
              Nova venda
            </button>
          </div>
        </div></ui-dialog
      >
    }`,
  styles: `
    :host {
      display: grid;
      grid-template-columns: minmax(0, 1fr) 380px;
      height: 100%;
    }
    .items {
      display: flex;
      flex-direction: column;
      gap: 16px;
      padding: 24px;
      overflow: hidden;
    }
    .list {
      flex: 1;
      overflow: auto;
    }
    thead {
      position: sticky;
      top: 0;
      background: #fff;
    }
    .last td {
      background: #fff8d6;
    }
    .list td:first-child {
      padding-left: 8px;
    }
    .start {
      flex: 1;
      display: grid;
      place-content: center;
      justify-items: center;
      gap: 8px;
      text-align: center;
    }
    .start h1 {
      font-size: 56px;
    }
    aside {
      display: flex;
      flex-direction: column;
      gap: 12px;
      padding: 24px;
      background: var(--shelf);
      overflow: auto;
    }
    .pay {
      min-height: 64px;
      font-size: 22px;
    }
    kbd {
      padding: 1px 7px;
      border: 1px solid currentColor;
      border-radius: 3px;
      font:
        500 14px Barlow,
        sans-serif;
    }
    dl {
      margin: 0;
    }
    dl div {
      display: flex;
      justify-content: space-between;
    }
    dd {
      margin: 0;
      font-weight: 600;
    }
    .hint {
      margin-top: auto;
      font-size: 14px;
    }
    ul {
      margin: 0;
      padding: 0;
      list-style: none;
    }
    li {
      display: flex;
      align-items: center;
      gap: 16px;
      padding: 10px 0;
      border-bottom: 1px solid var(--line);
    }
    li span {
      flex: 1;
    }
    @media (max-width: 900px) {
      :host {
        grid-template-columns: 1fr;
        grid-template-rows: auto auto;
        align-content: space-between;
        height: auto;
        min-height: 100%;
      }
      .items {
        overflow: visible;
      }
      .hint {
        display: none;
      }
    }
  `,
})
export class Sale {
  private readonly api = inject(Api);
  private readonly toasts = inject(Toasts);
  private readonly confirm = inject(Confirm);
  private readonly injector = inject(Injector);
  protected readonly session = inject(Session);
  private readonly search = viewChild(ProductSearch);

  /** Gravações em fila: o leitor de código é mais rápido que a rede e a ordem importa. */
  private queue: Promise<unknown> = Promise.resolve();
  protected readonly pending = signal(0);

  protected readonly order = signal<Order | null>(null);
  protected readonly items = computed(() => this.order()?.items ?? []);
  protected readonly discount = computed(() =>
    this.items().reduce((sum, i) => sum + i.discount, 0),
  );
  protected readonly last = signal<number | null>(null);
  protected readonly amount = signal<number | null>(null);
  protected readonly off = signal<number | null>(null);
  protected readonly weighing = signal<Product | null>(null);
  protected readonly editing = signal<Item | null>(null);
  protected readonly paying = signal(false);
  protected readonly choosing = signal(false);
  protected readonly done = signal<Order | null>(null);

  private readonly open = load(
    () => ({
      CompanyId: this.session.companyId(),
      UserId: this.session.userId(),
      Status: 'Pending' as const,
      PageSize: 50,
    }),
    (query) => this.api.get('/api/Order', { query }),
  );
  protected readonly waiting = computed(() =>
    (this.open.data()?.items ?? []).filter((o) => o.id !== this.order()?.id && o.amount > 0),
  );

  constructor() {
    // Recarregar a página não pode perder a venda em andamento.
    const saved = Number(localStorage.getItem(KEY));
    if (saved) void this.enqueue(() => this.restore(saved));
    this.focus();
  }

  /** Espera a janela sair da tela: enquanto ela existe, o navegador não deixa focar o que está atrás. */
  protected focus(): void {
    afterNextRender(() => this.search()?.focus(), { injector: this.injector });
  }
  protected print(): void {
    window.print();
  }

  protected shortcut(event: KeyboardEvent): void {
    if (document.querySelector('dialog[open]')) return;
    const action = {
      F2: () => this.focus(),
      F4: () => this.items().length && !this.pending() && this.paying.set(true),
      F8: () => this.items().length && this.hold(),
    }[event.key];
    if (!action) return;
    event.preventDefault();
    action();
  }

  protected picked({ product, quantity }: PickedProduct): void {
    if (product.type !== 'Unit' && quantity === null) {
      this.amount.set(null);
      this.weighing.set(product);
    } else void this.add(product, quantity ?? 1);
  }

  protected weigh(product: Product): void {
    this.weighing.set(null);
    void this.add(product, this.amount()!);
    this.focus();
  }

  protected edit(item: Item): void {
    this.amount.set(item.quantity);
    this.off.set(item.discount || null);
    this.editing.set(item);
  }

  protected async change(item: Item): Promise<void> {
    const body = { quantity: this.amount()!, discount: this.off() ?? 0 };
    const ok = await this.enqueue(async () =>
      this.show(
        await this.api.put('/api/Order/{id}/items/{productId}', {
          path: { id: this.order()!.id, productId: item.productId },
          body,
        }),
      ),
    );
    if (ok) {
      this.editing.set(null);
      this.focus();
    }
  }

  protected async remove(item: Item): Promise<void> {
    await this.enqueue(async () =>
      this.show(
        await this.api.delete('/api/Order/{id}/items/{productId}', {
          path: { id: this.order()!.id, productId: item.productId },
        }),
      ),
    );
    this.focus();
  }

  protected hold(): void {
    void this.enqueue(async () => {
      this.clear();
      this.open.reload();
      this.toasts.ok('Venda em espera.');
    });
  }

  protected resume(id: number): void {
    this.choosing.set(false);
    void this.enqueue(async () => {
      await this.restore(id);
      this.open.reload();
    });
    this.focus();
  }

  protected async discard(): Promise<void> {
    if (
      !(await this.confirm.ask({
        title: 'Cancelar esta venda?',
        text: 'Os itens lidos serão descartados. O estoque não muda.',
        action: 'Cancelar venda',
        danger: true,
      }))
    )
      return;
    await this.enqueue(async () => {
      await this.api.post('/api/Order/{id}/cancel', {
        path: { id: this.order()!.id },
        body: {
          userId: this.session.current.userId,
          reason: 'Cancelada no PDV antes do pagamento',
        },
      });
      this.clear();
      this.open.reload();
    });
    this.focus();
  }

  protected finished(order: Order): void {
    this.paying.set(false);
    this.done.set(order);
    this.clear();
    this.open.reload();
  }

  protected next(): void {
    this.done.set(null);
    this.focus();
  }

  private add(product: Product, quantity: number): Promise<boolean> {
    const item = { productId: product.id, barcode: null, quantity, discount: 0 };
    const { companyId, userId } = this.session.current;

    return this.enqueue(async () => {
      const current = this.order();
      this.show(
        current
          ? await this.api.post('/api/Order/{id}/items', { path: { id: current.id }, body: item })
          : await this.api.post('/api/Order', { body: { companyId, userId, items: [item] } }),
      );
      this.last.set(product.id);
    });
  }

  private async restore(id: number): Promise<void> {
    try {
      const order = await firstValueFrom(this.api.get('/api/Order/{id}', { path: { id } }));
      const { companyId, userId } = this.session.current;
      if (order.status === 'Pending' && order.companyId === companyId && order.userId === userId)
        this.show(order);
      else localStorage.removeItem(KEY);
    } catch (error) {
      if (error instanceof ApiError && error.status === 404) localStorage.removeItem(KEY);
      else throw error;
    }
  }

  private show(order: Order): void {
    this.order.set(order);
    localStorage.setItem(KEY, String(order.id));
  }
  private clear(): void {
    this.order.set(null);
    this.last.set(null);
    localStorage.removeItem(KEY);
  }

  private enqueue(action: () => Promise<void>): Promise<boolean> {
    this.pending.update((n) => n + 1);
    const result = this.queue
      .then(action)
      .then(
        () => true,
        (error: unknown) => {
          this.toasts.error(messageOf(error));
          return false;
        },
      )
      .finally(() => this.pending.update((n) => n - 1));
    this.queue = result;
    return result;
  }
}

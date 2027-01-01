import {
  ChangeDetectionStrategy,
  Component,
  Injector,
  afterNextRender,
  inject,
  signal,
  viewChild,
} from '@angular/core';
import { FORMATS } from '../../../core/format';
import { Session } from '../../../core/session';
import { Toasts } from '../../../core/toasts';
import { blockFor, blockMessage } from '../../../shared/catalog/blocks';
import { PickedProduct, Product, ProductSearch } from '../../../shared/catalog/product-search';
import { UI } from '../../../ui';
import { Confirm } from '../../../ui/confirm';
import { HeldSales } from '../components/held-sales';
import { ItemForm } from '../components/item-form';
import { Payment } from '../components/payment';
import { SaleDone } from '../components/sale-done';
import { Shelf } from '../components/shelf';
import { Ticket } from '../components/ticket';
import { WeightForm } from '../components/weight-form';
import { Order, OrderItem, SaleStore } from '../services/sale.store';

/** Tela de venda: junta a prateleira e o cupom e decide qual janela está aberta. */
@Component({
  selector: 'app-sale',
  imports: [
    UI,
    FORMATS,
    ProductSearch,
    Shelf,
    Ticket,
    WeightForm,
    ItemForm,
    HeldSales,
    Payment,
    SaleDone,
  ],
  providers: [SaleStore],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { '(document:keydown)': 'shortcut($event)', '[class.ticket]': "view() === 'ticket'" },
  template: ` <section>
      <div class="search">
        <ui-icon name="barcode" /><app-product-search
          [companyId]="session.current.companyId"
          label="Produto"
          placeholder="Leia o código, digite o nome ou 3*código"
          [note]="saleNote"
          (picked)="picked($event)"
        /><kbd title="Volta para este campo">F2</kbd>
      </div>
      <app-shelf (picked)="picked({ product: $event, quantity: null })" />
    </section>
    <app-ticket
      (edit)="editing.set($event)"
      (pay)="paying.set(true)"
      (hold)="hold()"
      (discard)="discard()"
      (showHeld)="choosing.set(true)"
    />
    <button
      type="button"
      class="switch"
      (click)="view.set(view() === 'shelf' ? 'ticket' : 'shelf')"
    >
      @if (view() === 'shelf') {
        <span>Ver venda ({{ sale.items().length }})</span><b>{{ sale.total() | money }}</b>
      } @else {
        <span>Voltar aos produtos</span>
      }
    </button>

    @if (weighing(); as p) {
      <ui-dialog [title]="p.name" [width]="400" (closed)="weighing.set(null); focus()"
        ><app-weight-form [type]="p.type" (confirmed)="weigh(p, $event)"
      /></ui-dialog>
    }
    @if (editing(); as i) {
      <ui-dialog [title]="i.productName" [width]="400" (closed)="editing.set(null); focus()"
        ><app-item-form [item]="i" (saved)="change(i, $event)"
      /></ui-dialog>
    }
    @if (choosing()) {
      <ui-dialog title="Vendas em espera" (closed)="choosing.set(false); focus()"
        ><app-held-sales (chosen)="resume($event)"
      /></ui-dialog>
    }
    @if (paying() && sale.order(); as o) {
      <ui-dialog
        title="Receber"
        [width]="480"
        (closed)="paying.set(false); shelf()?.reload(); focus()"
        ><app-payment [order]="o" (paid)="finished($event)"
      /></ui-dialog>
    }
    @if (done(); as o) {
      <ui-dialog title="Venda concluída" [width]="440" (closed)="next()"
        ><app-sale-done [order]="o" (next)="next()"
      /></ui-dialog>
    }`,
  styles: `
    :host {
      display: grid;
      grid-template-columns: minmax(0, 1fr) 400px;
      grid-template-rows: minmax(0, 1fr);
      height: 100%;
      background: var(--shelf);
    }
    section {
      display: grid;
      grid-template-rows: auto 1fr;
      gap: 16px;
      padding: 18px 24px;
      overflow: auto;
    }
    .search {
      position: sticky;
      top: -18px;
      z-index: 3;
      display: flex;
      align-items: center;
      gap: 12px;
      margin: -18px -24px 0;
      padding: 18px 24px 10px;
      background: var(--shelf);
    }
    .search ui-icon {
      font-size: 26px;
      color: var(--blue);
    }
    .search app-product-search {
      flex: 1;
    }
    .search app-product-search ::ng-deep > input {
      min-height: 54px;
      border: 2px solid var(--blue);
      font-size: 18px;
    }
    kbd {
      padding: 1px 7px;
      border: 1px solid var(--soft);
      border-radius: 3px;
      color: var(--soft);
      font:
        500 14px Barlow,
        sans-serif;
    }
    .switch {
      display: none;
    }
    @media (max-width: 1000px) {
      :host {
        grid-template-columns: minmax(0, 1fr) 340px;
      }
    }
    @media (max-width: 760px) {
      :host {
        grid-template-columns: 1fr;
        grid-template-rows: minmax(0, 1fr) auto;
      }
      section {
        padding: 14px 16px;
      }
      .search {
        top: -14px;
        margin: -14px -16px 0;
        padding: 14px 16px 8px;
      }
      kbd,
      app-ticket,
      :host(.ticket) section {
        display: none;
      }
      :host(.ticket) app-ticket {
        display: grid;
      }
      .switch {
        display: flex;
        justify-content: space-between;
        align-items: center;
        min-height: 60px;
        padding: 0 20px;
        border: 0;
        background: var(--blue);
        color: #fff;
        font:
          600 18px Barlow,
          sans-serif;
      }
      .switch b {
        padding: 2px 12px;
        background: var(--tag);
        color: var(--ink);
        font: 700 26px var(--display);
      }
    }
  `,
})
export class Sale {
  protected readonly sale = inject(SaleStore);
  protected readonly session = inject(Session);
  private readonly confirm = inject(Confirm);
  private readonly injector = inject(Injector);
  private readonly search = viewChild(ProductSearch);
  protected readonly shelf = viewChild(Shelf);
  private readonly toasts = inject(Toasts);

  /** No celular só cabe um lado por vez. */
  protected readonly view = signal<'shelf' | 'ticket'>('shelf');
  protected readonly weighing = signal<Product | null>(null);
  protected readonly editing = signal<OrderItem | null>(null);
  protected readonly choosing = signal(false);
  protected readonly paying = signal(false);
  protected readonly done = signal<Order | null>(null);

  constructor() {
    this.focus();
  }

  /** Espera a janela sair da tela: enquanto ela existe, o navegador não deixa focar o que está atrás. */
  protected focus(): void {
    // No toque, focar o campo abriria o teclado a cada produto.
    if (matchMedia('(pointer: coarse)').matches) return;
    afterNextRender(() => this.search()?.focus(), { injector: this.injector });
  }

  protected shortcut(event: KeyboardEvent): void {
    if (document.querySelector('dialog[open]')) return;
    const action = {
      F2: () => this.focus(),
      F4: () => this.sale.canPay() && this.paying.set(true),
      F8: () => this.sale.items().length && this.hold(),
    }[event.key];
    if (!action) return;
    event.preventDefault();
    action();
  }

  protected readonly saleNote = (product: Product): string | null =>
    blockFor(product, 'Sale', this.session.companyId()) ? 'Venda bloqueada' : null;

  protected picked({ product, quantity }: PickedProduct): void {
    const block = blockFor(product, 'Sale', this.session.current.companyId);
    if (block) {
      this.toasts.error(blockMessage(product, block));
      return this.focus();
    }
    if (product.type !== 'Unit' && quantity === null) return this.weighing.set(product);
    void this.add(product.id, quantity ?? 1);
    this.focus();
  }

  protected weigh(product: Product, quantity: number): void {
    this.weighing.set(null);
    void this.add(product.id, quantity);
    this.focus();
  }

  /** Uma recusa pode ser um bloqueio que a prateleira ainda não conhece. */
  private async add(productId: number, quantity: number): Promise<void> {
    if (!(await this.sale.add(productId, quantity))) this.shelf()?.reload();
  }

  protected async change(
    item: OrderItem,
    { quantity, discount }: { quantity: number; discount: number },
  ): Promise<void> {
    if (await this.sale.change(item.productId, quantity, discount)) {
      this.editing.set(null);
      this.focus();
    }
  }

  protected hold(): void {
    void this.sale.hold();
    this.view.set('shelf');
    this.focus();
  }
  protected resume(id: number): void {
    this.choosing.set(false);
    void this.sale.resume(id);
    this.focus();
  }

  protected async discard(): Promise<void> {
    const sure = await this.confirm.ask({
      title: 'Cancelar esta venda?',
      text: 'Os itens lidos serão descartados. O estoque não muda.',
      action: 'Cancelar venda',
      danger: true,
    });
    if (sure) {
      await this.sale.discard();
      this.view.set('shelf');
    }
    this.focus();
  }

  protected finished(order: Order): void {
    this.paying.set(false);
    this.done.set(order);
    this.sale.clear();
    this.view.set('shelf');
  }
  protected next(): void {
    this.done.set(null);
    this.focus();
  }
}

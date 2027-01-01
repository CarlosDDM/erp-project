import {
  ChangeDetectionStrategy,
  Component,
  Injector,
  afterNextRender,
  computed,
  effect,
  inject,
  signal,
  viewChild,
} from '@angular/core';
import { FORMATS } from '../../../core/format';
import { Session } from '../../../core/session';
import { Toasts } from '../../../core/toasts';
import { blockFor, blockMessage } from '../../../shared/catalog/blocks';
import {
  Packaging,
  activePackagings,
  lineName,
  scannedPackaging,
} from '../../../shared/catalog/packaging';
import { PickedProduct, Product, ProductSearch } from '../../../shared/catalog/product-search';
import type { PaymentMethod } from '../../../shared/sales/payment-methods';
import { UI } from '../../../ui';
import { Confirm } from '../../../ui/confirm';
import { HeldSales } from '../components/held-sales';
import { ItemForm } from '../components/item-form';
import { Payment } from '../components/payment';
import { QuickPay } from '../components/quick-pay';
import { SaleDone } from '../components/sale-done';
import { Shelf } from '../components/shelf';
import { PAY_BUTTONS, Ticket } from '../components/ticket';
import { WeightForm } from '../components/weight-form';
import { OrderItem, SaleStore } from '../services/sale.store';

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
    QuickPay,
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
          placeholder="Passe o código de barras ou digite o nome"
          [note]="saleNote"
          (picked)="picked($event)"
        /><kbd title="Volta para este campo. 3*código lê três unidades.">F2</kbd>
      </div>
      <app-shelf (picked)="picked({ product: $event, quantity: null })" />
    </section>
    <app-ticket
      (edit)="editing.set($event)"
      (pay)="receive($event)"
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
    @if (packing(); as c) {
      <ui-dialog [title]="c.product.name" [width]="400" (closed)="packing.set(null); focus()">
        <div class="choices">
          <button
            uiButton
            type="button"
            [disabled]="!c.product.currentPrice"
            (click)="choose(null)"
          >
            <span>Unidade</span><b>{{ c.product.currentPrice?.price | money }}</b>
          </button>
          @for (k of c.packagings; track k.id) {
            <button uiButton kind="secondary" type="button" (click)="choose(k)">
              <span>{{ k.name }}</span><b>{{ k.price | money }}</b>
            </button>
          }
        </div>
      </ui-dialog>
    }
    @if (editing(); as i) {
      <ui-dialog [title]="title(i)" [width]="400" (closed)="editing.set(null); focus()"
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
        [title]="splitting() ? 'Receber' : payTitle()"
        [width]="440"
        (closed)="paying.set(null); shelf()?.reload(); focus()"
      >
        @if (splitting()) {
          <app-payment [order]="o" />
        } @else {
          <app-quick-pay [order]="o" [method]="paying()!" (split)="splitting.set(true)" />
        }
      </ui-dialog>
    }
    @if (sale.completed(); as o) {
      <ui-dialog title="Venda concluída" [width]="440" (closed)="next()"
        ><app-sale-done [order]="o" (next)="next()"
      /></ui-dialog>
    }`,
  styles: `
    :host {
      display: grid;
      grid-template-columns: minmax(0, 1fr) 420px;
      grid-template-rows: minmax(0, 1fr);
      height: 100%;
    }
    section {
      display: grid;
      align-content: start;
      grid-template-columns: minmax(0, 1fr);
      gap: 16px;
      padding: 20px 24px;
      overflow: auto;
    }
    app-ticket {
      border-left: 1px solid var(--line);
    }
    .search {
      display: flex;
      align-items: center;
      gap: 12px;
      min-height: 64px;
      padding: 0 18px;
      border: 2px solid var(--action);
      border-radius: 8px;
      background: var(--surface);
      color: var(--action);
    }
    .search:focus-within {
      outline: 3px solid var(--action);
      outline-offset: 2px;
    }
    .search > ui-icon {
      font-size: 20px;
    }
    .search app-product-search {
      flex: 1;
    }
    .search app-product-search ::ng-deep > input:not(#_) {
      height: 56px;
      padding: 0;
      border: 0;
      outline: 0;
      font-size: 20px;
    }
    kbd {
      color: var(--soft);
      font: 400 14px var(--sans);
    }
    .switch {
      display: none;
    }
    .choices {
      display: grid;
      gap: 10px;
    }
    .choices button {
      justify-content: space-between;
      gap: 16px;
      min-height: 60px;
      white-space: normal;
      text-align: left;
    }
    @media (max-width: 1100px) {
      :host {
        grid-template-columns: minmax(0, 1fr) 360px;
      }
    }
    @media (max-width: 760px) {
      :host {
        grid-template-columns: minmax(0, 1fr);
        grid-template-rows: minmax(0, 1fr) auto;
      }
      section {
        gap: 12px;
        padding: 12px;
      }
      app-ticket {
        border: 0;
      }
      .search {
        min-height: 56px;
        padding: 0 12px;
      }
      .search app-product-search ::ng-deep > input:not(#_) {
        height: 48px;
        font-size: 16px;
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
        padding: 0 16px;
        border: 0;
        background: var(--action);
        color: #fff;
        font: 600 17px var(--sans);
        cursor: pointer;
      }
      .switch b {
        padding: 2px 12px;
        border-radius: 6px;
        background: var(--total);
        color: var(--ink);
        font-size: 22px;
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
  /** Produto tocado que também é vendido em caixa: o operador escolhe. */
  protected readonly packing = signal<{
    product: Product;
    packagings: Packaging[];
    quantity: number | null;
  } | null>(null);
  protected readonly title = lineName;
  protected readonly choosing = signal(false);
  protected readonly paying = signal<PaymentMethod | null>(null);
  protected readonly splitting = signal(false);
  protected readonly payTitle = computed(
    () => `Receber em ${PAY_BUTTONS.find((p) => p.method === this.paying())?.label}`,
  );
  constructor() {
    // O pagamento pode ser confirmado depois, por "Conferir de novo" ou ao recarregar a tela.
    effect(() => {
      if (!this.sale.completed()) return;
      this.paying.set(null);
      this.view.set('shelf');
    });
    this.focus();
  }

  /** Espera a janela sair da tela: enquanto ela existe, o navegador não deixa focar o que está atrás. */
  protected focus(): void {
    // No toque, focar o campo abriria o teclado a cada produto.
    if (matchMedia('(pointer: coarse)').matches) return;
    afterNextRender(() => this.search()?.focus(), { injector: this.injector });
  }

  protected shortcut(event: KeyboardEvent): void {
    const method = PAY_BUTTONS.find((p) => p.key === event.key)?.method;
    // As teclas de receber nunca chegam ao navegador: F5 recarregaria a página no meio da venda.
    if (method) event.preventDefault();
    if (document.querySelector('dialog[open]')) return;
    const action = method
      ? () => this.receive(method)
      : {
          F2: () => this.focus(),
          F8: () => this.sale.items().length && this.hold(),
        }[event.key];
    if (!action) return;
    event.preventDefault();
    action();
  }

  protected receive(method: PaymentMethod): void {
    if (!this.sale.canPay()) return;
    this.splitting.set(false);
    this.paying.set(method);
  }

  protected readonly saleNote = (product: Product): string | null =>
    blockFor(product, 'Sale', this.session.companyId()) ? 'Venda bloqueada' : null;

  protected picked({ product, quantity, scanned }: PickedProduct): void {
    const block = blockFor(product, 'Sale', this.session.current.companyId);
    if (block) {
      this.toasts.error(blockMessage(product, block));
      return this.focus();
    }
    if (product.type !== 'Unit' && quantity === null) return this.weighing.set(product);

    // O código lido já diz o que é. Tocando ou buscando pelo nome, a pessoa escolhe.
    const read = scannedPackaging(product);
    const packagings = activePackagings(product).filter((k) => k.price != null);
    if (!scanned && packagings.length) return this.packing.set({ product, packagings, quantity });
    this.sell(product, quantity, read);
  }

  protected choose(packaging: Packaging | null): void {
    const { product, quantity } = this.packing()!;
    this.packing.set(null);
    this.sell(product, quantity, packaging);
  }

  /** Sem quantidade digitada: uma embalagem, ou um múltiplo do produto avulso. */
  private sell(product: Product, quantity: number | null, packaging: Packaging | null): void {
    const multiple = packaging ? null : product.saleMultiple;
    void this.add(product.id, quantity ?? multiple ?? 1, packaging?.id ?? null).then((added) => {
      if (added && multiple && quantity === null)
        this.toasts.ok(
          `${product.name} é vendido de ${multiple} em ${multiple}: entraram ${multiple}.`,
        );
    });
    this.focus();
  }

  protected weigh(product: Product, quantity: number): void {
    this.weighing.set(null);
    void this.add(product.id, quantity);
    this.focus();
  }

  /** Uma recusa pode ser um bloqueio que a prateleira ainda não conhece. */
  private async add(
    productId: number,
    quantity: number,
    packagingId: number | null = null,
  ): Promise<boolean> {
    const added = await this.sale.add(productId, quantity, packagingId);
    if (!added) this.shelf()?.reload();
    return added;
  }

  protected async change(
    item: OrderItem,
    { quantity, discount }: { quantity: number; discount: number },
  ): Promise<void> {
    if (await this.sale.change(item, quantity, discount)) {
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

  protected next(): void {
    this.sale.completed.set(null);
    this.focus();
  }
}

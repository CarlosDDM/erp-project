import { Injectable, computed, inject, signal } from '@angular/core';
import { firstValueFrom, map } from 'rxjs';
import { PAGE_SIZE, allPages } from '../../../core/all-pages';
import { ApiError, Schema } from '../../../core/api/api';
import { load, messageOf } from '../../../core/load';
import { Session } from '../../../core/session';
import { Toasts } from '../../../core/toasts';
import { SaleService } from './sale.service';

export type Order = Schema['OrderResponse'];
export type OrderItem = Schema['OrderItemResponse'];

const KEY = 'erp.venda';

/** Estado da venda em andamento. As telas do PDV leem daqui e pedem mudanças por aqui. */
@Injectable()
export class SaleStore {
  private readonly saleService = inject(SaleService);
  private readonly session = inject(Session);
  private readonly toasts = inject(Toasts);

  /** Gravações em fila: o leitor de código é mais rápido que a rede e a ordem importa. */
  private queue: Promise<unknown> = Promise.resolve();
  private readonly waitingWrites = signal(0);

  readonly order = signal<Order | null>(null);
  /** Último produto lido, para destacar a linha. */
  readonly last = signal<number | null>(null);
  readonly busy = computed(() => this.waitingWrites() > 0);
  readonly items = computed(() => this.order()?.items ?? []);
  readonly total = computed(() => this.order()?.amount ?? 0);
  readonly discount = computed(() => this.items().reduce((sum, i) => sum + i.discount, 0));
  readonly canPay = computed(() => this.items().length > 0 && !this.busy());

  private readonly pending = load(
    () => ({
      CompanyId: this.session.companyId(),
      UserId: this.session.userId(),
      Status: 'Pending' as const,
    }),
    (query) =>
      allPages((Page) => this.saleService.list({ ...query, Page, PageSize: PAGE_SIZE })).pipe(
        map((items) => ({ items })),
      ),
  );
  readonly held = computed(() =>
    (this.pending.data()?.items ?? []).filter((o) => o.id !== this.order()?.id && o.amount > 0),
  );

  constructor() {
    // Recarregar a página não pode perder a venda em andamento.
    const saved = Number(localStorage.getItem(KEY));
    if (saved) void this.enqueue(() => this.restore(saved));
  }

  add(productId: number, quantity: number): Promise<boolean> {
    const item = { productId, barcode: null, quantity, discount: 0 };
    const { companyId, userId } = this.session.current;

    return this.enqueue(async () => {
      const current = this.order();
      this.show(
        current
          ? await this.saleService.addItem(current.id, item)
          : await this.saleService.create({ companyId, userId, items: [item] }),
      );
      this.last.set(productId);
    });
  }

  change(productId: number, quantity: number, discount: number): Promise<boolean> {
    return this.enqueue(async () =>
      this.show(
        await this.saleService.updateItem(this.order()!.id, productId, { quantity, discount }),
      ),
    );
  }

  remove(productId: number): Promise<boolean> {
    return this.enqueue(async () =>
      this.show(await this.saleService.removeItem(this.order()!.id, productId)),
    );
  }

  hold(): Promise<boolean> {
    return this.enqueue(async () => {
      this.clear();
      this.toasts.ok('Venda em espera.');
    });
  }

  resume(id: number): Promise<boolean> {
    return this.enqueue(async () => {
      await this.restore(id);
      this.pending.reload();
    });
  }

  discard(): Promise<boolean> {
    return this.enqueue(async () => {
      await this.saleService.cancel(this.order()!.id, {
        userId: this.session.current.userId,
        reason: 'Cancelada no PDV antes do pagamento',
      });
      this.clear();
    });
  }

  /** Esvazia o caixa para o próximo cliente; a venda continua gravada na API. */
  clear(): void {
    this.order.set(null);
    this.last.set(null);
    localStorage.removeItem(KEY);
    this.pending.reload();
  }

  private async restore(id: number): Promise<void> {
    try {
      const order = await firstValueFrom(this.saleService.find(id));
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

  private enqueue(action: () => Promise<void>): Promise<boolean> {
    this.waitingWrites.update((n) => n + 1);
    const result = this.queue
      .then(action)
      .then(
        () => true,
        (error: unknown) => {
          this.toasts.error(messageOf(error));
          return false;
        },
      )
      .finally(() => this.waitingWrites.update((n) => n - 1));
    this.queue = result;
    return result;
  }
}

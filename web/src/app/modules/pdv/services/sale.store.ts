import { Injectable, computed, inject, signal } from '@angular/core';
import { firstValueFrom, map } from 'rxjs';
import { PAGE_SIZE, allPages } from '../../../core/all-pages';
import { ApiError, BodyOf, Schema } from '../../../core/api/api';
import { load, messageOf } from '../../../core/load';
import { Session } from '../../../core/session';
import { Toasts } from '../../../core/toasts';
import { packagesOf } from '../../../shared/catalog/packaging';
import { Check, Doubt, doubtful, notSaved, unsure } from './doubt';
import { Register } from './register.store';
import { SaleService } from './sale.service';

export type Order = Schema['OrderResponse'];
export type OrderItem = Schema['OrderItemResponse'];
type Payments = BodyOf<'post', '/api/Order/{id}/checkout'>['payments'];

/** As chaves levam o operador: trocar de pessoa no meio do dia não descarta a venda de quem saiu. */
const KEY = 'erp.venda';
/** A venda com um pagamento enviado: se a tela recarregar e ela estiver paga, mostra o troco. */
const PAYING = 'erp.venda.recebendo';

const TIMED_OUT = 'o servidor não respondeu a tempo';

/** Uma linha da venda é um produto avulso ou uma embalagem dele. */
export const lineKey = (productId: number, packagingId: number | null): string =>
  `${productId}:${packagingId ?? 0}`;

/**
 * Estado da venda em andamento. As telas do PDV leem daqui e pedem mudanças por aqui.
 *
 * Nenhuma gravação é repetida sozinha: sem resposta, a venda é relida e a tela mostra o que ficou gravado.
 */
@Injectable()
export class SaleStore {
  private readonly saleService = inject(SaleService);
  private readonly session = inject(Session);
  private readonly toasts = inject(Toasts);
  private readonly register = inject(Register);
  private readonly doubt = new Doubt();
  /** Quem começou: uma resposta que chega depois de "Sair do PDV" não pode cair em outra pessoa. */
  private readonly operatorId = this.session.current.userId;

  /** Gravações em fila: o leitor de código é mais rápido que a rede e a ordem importa. */
  private queue: Promise<unknown> = Promise.resolve();
  private readonly waitingWrites = signal(0);
  private paymentQueued = false;

  readonly order = signal<Order | null>(null);
  /** Venda recém-paga, para a tela mostrar o troco. */
  readonly completed = signal<Order | null>(null);
  readonly unconfirmed = this.doubt.unconfirmed.asReadonly();
  /** Última linha lida, para destacá-la. */
  readonly last = signal<string | null>(null);
  readonly busy = computed(() => this.waitingWrites() > 0);
  readonly items = computed(() => this.order()?.items ?? []);
  readonly total = computed(() => this.order()?.amount ?? 0);
  readonly discount = computed(() => this.items().reduce((sum, i) => sum + i.discount, 0));
  readonly canPay = computed(() => this.items().length > 0 && !this.busy() && !this.unconfirmed());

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
    const saved = Number(localStorage.getItem(this.key(KEY)));
    if (saved) void this.enqueue(() => this.doubt.verify(() => this.restore(saved)));
  }

  /** Numa embalagem, a quantidade é de embalagens. */
  add(productId: number, quantity: number, packagingId: number | null = null): Promise<boolean> {
    const item = { productId, barcode: null, quantity, discount: 0, packagingId };

    return this.enqueue(async () => {
      const current = this.order();
      if (current) {
        const before = quantityOf(current, productId, packagingId);
        // Em milésimos, como a API: 0,1 + 0,2 não pode virar 0,30000000000000004.
        const after = Math.round((before + quantity) * 1000) / 1000;
        await this.write(
          () => this.saleService.addItem(current.id, { ...item, expectedQuantity: before }),
          current.id,
          (order) => quantityOf(order, productId, packagingId) >= after,
          `O item não foi gravado: ${TIMED_OUT}. Leia de novo.`,
        );
      } else await this.create(item);
      this.last.set(lineKey(productId, packagingId));
    });
  }

  change(line: OrderItem, quantity: number, discount: number): Promise<boolean> {
    const { productId, packagingId } = line;
    return this.edit(
      (id) => this.saleService.updateItem(id, productId, { quantity, discount }, packagingId),
      (order) => {
        const now = lineOf(order, productId, packagingId);
        return !!now && packagesOf(now) === quantity && now.discount === discount;
      },
    );
  }

  remove({ productId, packagingId }: OrderItem): Promise<boolean> {
    return this.edit(
      (id) => this.saleService.removeItem(id, productId, packagingId),
      (order) => !lineOf(order, productId, packagingId),
    );
  }

  /** O troco e o total são os que o servidor gravou. */
  pay(payments: Payments): Promise<boolean> {
    // Um toque duplo antes de o botão travar não pode enviar dois pagamentos.
    if (this.paymentQueued) return Promise.resolve(false);
    this.paymentQueued = true;

    return this.enqueue(async () => {
      const current = this.order();
      if (!current) return;
      localStorage.setItem(this.key(PAYING), String(current.id));

      try {
        this.finish(
          await this.saleService.checkout(current.id, {
            payments,
            expectedTotal: current.amount,
          }),
        );
      } catch (error) {
        if (!doubtful(error)) {
          localStorage.removeItem(this.key(PAYING));
          throw error;
        }
        await this.doubt.verify(async () => {
          const order = await this.reread(current.id);
          if (order.status === 'Approved') return;
          if (order.status !== 'Pending') throw notSaved('Essa venda foi cancelada.');
          throw unsure(error)
            ? notSaved(`O pagamento não foi registrado: ${TIMED_OUT}. Confira e conclua de novo.`)
            : error;
        });
      }
    }).finally(() => {
      this.paymentQueued = false;
      // A venda pode ter aberto o caixa, ou a loja passou a pedir o dinheiro antes: relê o que vale agora.
      if (!this.register.open()) this.register.state.reload();
    });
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
      const current = this.order();
      if (!current) return;

      try {
        await this.saleService.cancel(current.id, {
          userId: this.session.current.userId,
          reason: 'Cancelada no PDV antes do pagamento',
        });
        this.clear();
      } catch (error) {
        if (!doubtful(error)) throw error;
        await this.doubt.verify(async () => {
          if ((await this.reread(current.id)).status === 'Pending')
            throw unsure(error)
              ? notSaved(`A venda não foi cancelada: ${TIMED_OUT}. Cancele de novo.`)
              : error;
        });
      }
    });
  }

  /** "Conferir de novo". */
  recheck(): Promise<boolean> {
    return this.enqueue(async () => {
      const check = this.unconfirmed();
      if (check) await this.doubt.verify(check);
    }, true);
  }

  /** Esvazia o caixa para o próximo cliente; a venda continua gravada na API. */
  clear(): void {
    this.order.set(null);
    this.last.set(null);
    localStorage.removeItem(this.key(KEY));
    localStorage.removeItem(this.key(PAYING));
    this.pending.reload();
  }

  private edit(
    send: (id: number) => Promise<Order>,
    applied: (order: Order) => boolean,
  ): Promise<boolean> {
    return this.enqueue(async () => {
      const id = this.order()?.id;
      if (id === undefined) return;
      await this.write(
        () => send(id),
        id,
        applied,
        `A alteração não foi gravada: ${TIMED_OUT}. Faça de novo.`,
      );
    });
  }

  /** Grava na venda aberta; na dúvida, relê e vê se a mudança está lá. */
  private async write(
    send: () => Promise<Order>,
    id: number,
    applied: (order: Order) => boolean,
    lost: string,
  ): Promise<void> {
    try {
      this.show(await send());
    } catch (error) {
      if (!doubtful(error)) throw error;
      await this.doubt.verify(async () => {
        const order = await this.reread(id);
        // Um pagamento atrasado fechou a venda: o que se tentou agora não entrou nela.
        if (order.status !== 'Pending')
          throw notSaved('A venda anterior já tinha sido encerrada. Leia o item de novo.');
        if (error.status === 409) throw error;
        if (!applied(order)) throw notSaved(lost);
      });
    }
  }

  private async create(item: Schema['OrderItemRequest']): Promise<void> {
    const { companyId, userId } = this.session.current;
    const known = new Set(this.pending.data()?.items.map((o) => o.id));

    try {
      this.show(await this.saleService.create({ companyId, userId, items: [item] }));
    } catch (error) {
      if (!unsure(error)) throw error;
      // A venda pode ter sido gravada sem a tela saber o número: procura a que apareceu agora.
      await this.doubt.verify(async () => {
        const recent = await firstValueFrom(
          this.saleService.list({
            CompanyId: companyId,
            UserId: userId,
            Status: 'Pending',
            PageSize: 5,
          }),
        );
        for (const summary of recent.items.filter((o) => !known.has(o.id))) {
          const order = await firstValueFrom(this.saleService.find(summary.id));
          const [first, ...others] = order.items;
          if (!others.length && first?.productId === item.productId)
            if (first.packagingId === item.packagingId && packagesOf(first) === item.quantity)
              return this.show(order);
        }
        throw notSaved(`O item não foi gravado: ${TIMED_OUT}. Leia de novo.`);
      });
    }
  }

  /** Lê a venda e passa a tela para a situação dela. */
  private async reread(id: number): Promise<Order> {
    const order = await firstValueFrom(this.saleService.find(id));

    if (order.status === 'Pending') this.show(order);
    else if (order.status === 'Approved' && Number(localStorage.getItem(this.key(PAYING))) === id)
      this.finish(order);
    else this.clear();

    return order;
  }

  private finish(order: Order): void {
    this.completed.set(order);
    this.clear();
  }

  private async restore(id: number): Promise<void> {
    try {
      const order = await firstValueFrom(this.saleService.find(id));
      const { companyId, userId } = this.session.current;
      const mine = order.companyId === companyId && order.userId === userId;

      if (mine && order.status === 'Pending') this.show(order);
      else if (
        mine &&
        order.status === 'Approved' &&
        Number(localStorage.getItem(this.key(PAYING))) === id
      )
        this.finish(order);
      else localStorage.removeItem(this.key(KEY));
    } catch (error) {
      if (error instanceof ApiError && error.status === 404) localStorage.removeItem(this.key(KEY));
      else throw error;
    }
  }

  private key(name: string): string {
    return `${name}.${this.operatorId}`;
  }

  private show(order: Order): void {
    this.order.set(order);
    localStorage.setItem(this.key(KEY), String(order.id));
  }

  private enqueue(action: Check, checking = false): Promise<boolean> {
    this.waitingWrites.update((n) => n + 1);
    const result = this.queue
      .then(() => {
        if (!checking && this.unconfirmed())
          throw notSaved('Confira a última operação antes de continuar. Esta não foi feita.');
        return action();
      })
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

const lineOf = (
  order: Order,
  productId: number,
  packagingId: number | null | undefined,
): OrderItem | undefined =>
  order.items.find((i) => i.productId === productId && i.packagingId === (packagingId ?? null));

/** Na unidade em que a linha é vendida: embalagens ou unidades. */
const quantityOf = (order: Order, productId: number, packagingId: number | null): number => {
  const line = lineOf(order, productId, packagingId);
  return line ? packagesOf(line) : 0;
};

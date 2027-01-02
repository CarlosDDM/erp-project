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
import { RouterLink } from '@angular/router';
import type { Schema } from '../../../core/api/api';
import { FORMATS } from '@erp/comum/core/format';
import { messageOf } from '@erp/comum/core/load';
import { Session } from '@erp/comum/core/session';
import { Toasts } from '@erp/comum/core/toasts';
import { PickedProduct, ProductSearch } from '@erp/comum/catalog/product-search';
import { UI } from '@erp/comum/ui';
import { Confirm } from '@erp/comum/ui/confirm';
import { chargeText, decided, differences, matches } from './receipt-differences';
import { ReceiptSteps } from './receipt-steps';
import { day, moment, receiptTitle } from './receipt-title';
import { ReceiptsService } from './receipts.service';

type Receipt = Schema['ReceiptResponse'];
type Line = Schema['ReceiptLineResponse'];
type Action = Schema['ReceiptDecisionAction'];

const EVENTS: Record<Schema['GoodsReceiptEventType'], string> = {
  Created: 'Lançada',
  Edited: 'Alterada',
  Sent: 'Mandada conferir',
  CountFinished: 'Contagem finalizada',
  RecountRequested: 'Pedida nova contagem',
  DifferenceResolved: 'Diferença resolvida',
  Completed: 'Concluída',
  Canceled: 'Cancelada',
  Reversed: 'Estornada',
};

/** Uma nota que já saiu do rascunho: a contagem, as diferenças, o que entrou e o histórico. */
@Component({
  selector: 'app-receipt-view',
  imports: [UI, FORMATS, FormsModule, RouterLink, ProductSearch, ReceiptSteps],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './receipt-view.html',
  styleUrl: './receipt-view.css',
})
export class ReceiptView {
  readonly receipt = input.required<Receipt>();
  readonly changed = output<Receipt>();
  /** Uma ação foi recusada ou ficou sem resposta: é preciso reler a nota. */
  readonly stale = output<void>();

  private readonly receiptsService = inject(ReceiptsService);
  private readonly session = inject(Session);
  private readonly toasts = inject(Toasts);
  private readonly confirm = inject(Confirm);

  protected readonly busy = signal(false);
  /** A diferença aberta na janela. */
  protected readonly asking = signal<{ line: Line; action: Action } | null>(null);
  protected readonly reason = signal('');
  protected readonly cost = signal<number | null>(null);

  protected readonly differences = differences;
  protected readonly matches = matches;
  protected readonly decided = decided;
  protected readonly day = day;
  protected readonly events = EVENTS;

  protected readonly title = computed(() => receiptTitle(this.receipt().number));
  protected readonly counted = computed(() => this.receipt().countedBy.join(' e '));
  protected readonly subtitle = computed(() => {
    const r = this.receipt();
    const last = (type: Schema['GoodsReceiptEventType']) =>
      [...r.events].reverse().find((e) => e.type === type);
    const signed = (verb: string, type: Schema['GoodsReceiptEventType']) => {
      const event = last(type)!;
      return `${r.supplierName}. ${verb} por ${event.userName} ${moment(event.createdAt)}`;
    };

    switch (r.status) {
      case 'AwaitingCount':
        return signed('Mandada conferir', last('RecountRequested') ? 'RecountRequested' : 'Sent');
      case 'Completed':
        return signed('Concluída', 'Completed');
      case 'Reversed':
        return signed('Estornada', 'Reversed');
      case 'Canceled':
        return signed('Cancelada', 'Canceled');
      default: {
        const finished = last('CountFinished')!;
        return `${r.supplierName}. Contada por ${this.counted() || finished.userName} ${moment(finished.createdAt)}`;
      }
    }
  });

  protected readonly open = computed(() =>
    ['AwaitingCount', 'Counted', 'Divergent'].includes(this.receipt().status),
  );
  protected readonly comparing = computed(() =>
    ['Counted', 'Divergent'].includes(this.receipt().status),
  );
  protected readonly different = computed(
    () => this.receipt().lines.filter((l) => !matches(l)).length,
  );
  protected readonly pending = computed(
    () => this.receipt().lines.filter((l) => !matches(l) && !l.decision).length,
  );
  protected readonly notes = computed(() => this.receipt().lines.filter((l) => l.note));
  protected readonly charge = computed(() => chargeText(this.receipt().lines));

  /** "1ª contagem: Arroz 24; Café 40 (2 avariados)." */
  protected previous(count: Schema['ReceiptPreviousCountResponse']): string {
    const qty = (value: number) => value.toLocaleString('pt-BR', { maximumFractionDigits: 3 });
    const lines = count.lines.map(
      (l) => `${l.name} ${qty(l.counted)}${l.damaged ? ` (${qty(l.damaged)} avariados)` : ''}`,
    );
    return `${count.round}ª contagem: ${lines.join('; ') || 'nada foi contado'}.`;
  }

  /** Quanto o item tem além da nota: só disso se informa o custo. */
  protected beyond(line: Line): number {
    return line.good - line.expected;
  }

  protected ask(line: Line, action: Action): void {
    this.reason.set('');
    this.cost.set(null);
    this.asking.set({ line, action });
  }

  protected async resolve(
    line: Line,
    action: Action,
    extra: { reason?: string; unitCost?: number | null; linkedProductId?: number } = {},
  ): Promise<void> {
    this.asking.set(null);
    await this.run(() =>
      this.receiptsService.resolve(this.receipt().id, {
        ...this.who(),
        action,
        productId: line.productId,
        code: line.code,
        reason: extra.reason || null,
        unitCost: extra.unitCost ?? null,
        linkedProductId: extra.linkedProductId ?? null,
      }),
    );
  }

  protected link(line: Line, { product }: PickedProduct): void {
    void this.resolve(line, 'Link', { linkedProductId: product.id });
  }

  protected async giveBack(line: Line): Promise<void> {
    const ok = await this.confirm.ask({
      title: `Devolver ${line.name}?`,
      text: 'O item não entra no estoque. Separe-o para o fornecedor levar.',
      action: 'Devolver',
    });
    if (ok) await this.resolve(line, 'Return');
  }

  protected async recount(): Promise<void> {
    const ok = await this.confirm.ask({
      title: 'Pedir nova contagem?',
      text: 'A nota volta para a Conferência e é contada do zero. A contagem atual fica guardada no histórico.',
      action: 'Pedir nova contagem',
    });
    if (ok)
      await this.run(
        () => this.receiptsService.recount(this.receipt().id, this.who()),
        'A nota voltou para contagem.',
      );
  }

  protected async complete(): Promise<void> {
    const ok = await this.confirm.ask({
      title: 'Concluir a entrada?',
      text: 'A mercadoria entra no estoque e o custo muda agora.',
      action: 'Concluir entrada',
    });
    if (ok)
      await this.run(
        () => this.receiptsService.complete(this.receipt().id, this.who()),
        'Entrada concluída.',
      );
  }

  protected async cancel(): Promise<void> {
    const reason = await this.confirm.ask({
      title: 'Cancelar a nota?',
      text: 'Nada entra no estoque. A nota fica no histórico como cancelada.',
      reason: 'Motivo',
      action: 'Cancelar nota',
      danger: true,
    });
    if (reason)
      await this.run(
        () =>
          this.receiptsService.cancel(this.receipt().id, {
            userId: this.session.current.userId,
            reason,
          }),
        'Nota cancelada.',
      );
  }

  protected async reverse(): Promise<void> {
    const reason = await this.confirm.ask({
      title: 'Estornar a entrada?',
      text: 'O que entrou sai do estoque e o custo médio é acertado. Nada é apagado do histórico.',
      reason: 'Motivo do estorno',
      action: 'Estornar',
      danger: true,
    });
    if (reason)
      await this.run(
        () =>
          this.receiptsService.reverse(this.receipt().id, {
            userId: this.session.current.userId,
            reason,
          }),
        'Entrada estornada.',
      );
  }

  protected reload(): void {
    this.stale.emit();
  }

  private who() {
    return { userId: this.session.current.userId, version: this.receipt().version };
  }

  private async run(action: () => Promise<Receipt>, success?: string): Promise<void> {
    if (this.busy()) return;
    this.busy.set(true);

    try {
      this.changed.emit(await action());
      if (success) this.toasts.ok(success);
    } catch (error) {
      this.toasts.error(messageOf(error));
      this.stale.emit();
    } finally {
      this.busy.set(false);
    }
  }
}

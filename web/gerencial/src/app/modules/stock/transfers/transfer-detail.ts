import { ChangeDetectionStrategy, Component, computed, inject, input, output } from '@angular/core';
import { FORMATS } from '@erp/comum/core/format';
import { load } from '@erp/comum/core/load';
import { Session } from '@erp/comum/core/session';
import { createTask } from '@erp/comum/core/task';
import { blockFor, blockMessage } from '@erp/comum/catalog/blocks';
import { UI } from '@erp/comum/ui';
import { TransfersService } from './transfers.service';

@Component({
  selector: 'app-transfer-detail',
  imports: [UI, FORMATS],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<ui-load [of]="detail">
    @if (detail.data(); as d) {
      <div class="stack">
        <div class="row">
          <ui-badge [value]="d.status" /><span
            >{{ d.fromCompanyName }} para {{ d.toCompanyName }}</span
          >
        </div>
        <div class="box">
          <table class="list">
            <thead>
              <tr>
                <th>Produto</th>
                <th class="num">Quantidade</th>
              </tr>
            </thead>
            <tbody>
              @for (i of d.items; track i.id) {
                <tr>
                  <th class="m-title">{{ i.productName }}</th>
                  <td class="num m-value">{{ i.quantity | qty }}</td>
                </tr>
              }
            </tbody>
          </table>
        </div>
        @for (w of warnings(); track w) {
          <p class="blocked" role="alert">{{ w }}</p>
        }
        <div class="row end">
          @if (d.status === 'Pending') {
            <button
              uiButton
              kind="secondary"
              type="button"
              [busy]="task.busy()"
              (click)="act('cancel')"
            >
              Cancelar transferência</button
            ><button
              uiButton
              type="button"
              [busy]="task.busy()"
              [disabled]="warnings().length > 0 || products.loading()"
              (click)="act('send')"
            >
              Enviar
            </button>
          }
          @if (d.status === 'Sent') {
            <button uiButton type="button" [busy]="task.busy()" (click)="act('receive')">
              Confirmar recebimento
            </button>
          }
        </div>
      </div>
    }
  </ui-load>`,
  styles:
    '.blocked { max-width: none; padding: 10px 12px; border-radius: 6px; background: var(--red-tint); color: var(--red); font-weight: 600; }',
})
export class TransferDetail {
  readonly id = input.required<number>();
  readonly changed = output<void>();
  private readonly transfersService = inject(TransfersService);
  private readonly session = inject(Session);
  protected readonly task = createTask();
  protected readonly detail = load(
    () => this.id(),
    (id) => this.transfersService.find(id),
  );

  /** Os produtos da transferência, para saber de bloqueios; só importa antes de enviar. */
  protected readonly products = load(
    () => {
      const transfer = this.detail.data();
      return transfer?.status === 'Pending' ? transfer.items.map((i) => i.productId) : undefined;
    },
    (ids) => this.transfersService.products(ids),
  );
  /** A API recusa o envio: avisa antes do clique. */
  protected readonly warnings = computed(() => {
    const transfer = this.detail.data();
    if (transfer?.status !== 'Pending') return [];
    const products = this.products.data() ?? [];

    return transfer.items.flatMap((item) => {
      const product = products.find((p) => p.id === item.productId);
      const block = product && blockFor(product, 'StockEntry', transfer.toCompanyId);
      return block ? [blockMessage(product, block, 'na loja de destino')] : [];
    });
  });

  protected async act(action: 'send' | 'receive' | 'cancel'): Promise<void> {
    const body = { userId: this.session.current.userId };
    const calls = {
      send: () => this.transfersService.send(this.id(), body),
      receive: () => this.transfersService.receive(this.id(), body),
      cancel: () => this.transfersService.cancel(this.id()),
    };
    const messages = {
      send: 'Transferência enviada.',
      receive: 'Transferência recebida.',
      cancel: 'Transferência cancelada.',
    };
    if (await this.task.run(calls[action], messages[action])) {
      this.detail.reload();
      this.changed.emit();
    }
  }
}

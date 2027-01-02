import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  computed,
  effect,
  inject,
  input,
  output,
  signal,
} from '@angular/core';
import { RouterLink } from '@angular/router';
import { Access } from '@erp/comum/core/access';
import { FORMATS } from '@erp/comum/core/format';
import { load, messageOf } from '@erp/comum/core/load';
import { Session } from '@erp/comum/core/session';
import { createTask } from '@erp/comum/core/task';
import { Toasts } from '@erp/comum/core/toasts';
import { UI } from '@erp/comum/ui';
import { Confirm } from '@erp/comum/ui/confirm';
import { InboundAction, InboundService } from './inbound.service';
import { ATTEMPTS, badgeOf, numberOf } from '../labels';
import { shortcuts } from './shortcuts';

/** Um pedido recebido: o que falhou, o que fazer, e o que foi tentado. */
@Component({
  selector: 'app-inbound-detail',
  imports: [UI, FORMATS, RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<ui-load [of]="detail"
    ><div class="stack">
      @if (detail.data(); as d) {
        <div class="row">
          <ui-badge [text]="badge().label" [tone]="badge().tone" />
          <strong>Pedido {{ number(d.order) }}</strong>
          <span class="soft"
            >{{ d.order.channelName }}, {{ d.order.companyName }}. Recebido
            {{ d.order.receivedAt | when }}.</span
          >
          @if (d.order.orderId) {
            @if (access.can('sales')) {
              <a [routerLink]="['/vendas']" [queryParams]="{ venda: d.order.orderId }"
                >Venda {{ d.order.orderId }}</a
              >
            } @else {
              <span>Venda {{ d.order.orderId }}</span>
            }
          }
        </div>
        @if (d.order.status === 'Received') {
          <p class="soft" role="status">Na fila para processar. Esta janela se atualiza sozinha.</p>
        }

        @if (problems().length) {
          <section class="issues bad-box" role="alert" aria-label="Erros do pedido">
            <h3>{{ d.order.needsReview ? 'Para conferir' : 'O que precisa de atenção' }}</h3>
            <ul>
              @for (i of problems(); track $index) {
                <li>
                  <strong>{{ i.message }}</strong>
                  <span>{{ i.fix }}</span>
                  <span class="links">
                    @for (s of i.links; track s.label) {
                      <a [routerLink]="s.link" [queryParams]="s.query ?? {}">{{ s.label }}</a>
                    }
                  </span>
                </li>
              }
            </ul>
          </section>
        }
        @if (notes().length) {
          <section class="issues" aria-label="Avisos">
            <h3>Avisos</h3>
            <ul>
              @for (i of notes(); track $index) {
                <li>
                  <strong>{{ i.message }}</strong><span class="soft">{{ i.fix }}</span>
                </li>
              }
            </ul>
          </section>
        }

        @if (d.items.length) {
          <div class="box">
            <table class="list">
              <thead>
                <tr>
                  <th>Produto no canal</th>
                  <th>No estoque</th>
                  <th class="num">Qtd.</th>
                  <th class="num">Preço</th>
                  <th class="num">Desconto</th>
                  <th class="num">Total</th>
                </tr>
              </thead>
              <tbody>
                @for (i of d.items; track i.line) {
                  <tr [class.failed]="failed().has(i.line)">
                    <th class="m-title">
                      {{ i.name ?? i.sku ?? i.barcode ?? 'Item ' + i.line }}
                      @if (i.barcode ?? i.sku; as code) {
                        <small class="soft">Código {{ code }}</small>
                      }
                      @if (failed().has(i.line)) {
                        <span class="sr-only">, com erro</span>
                      }
                    </th>
                    <td class="m-sub">
                      {{ i.productName ?? (d.order.status === 'Received' ? '' : 'Não encontrado') }}
                    </td>
                    <td class="num" data-label="Quantidade">{{ i.quantity | qty }}</td>
                    <td class="num" data-label="Preço">{{ i.unitPrice | money }}</td>
                    <td class="num" data-label="Desconto">{{ i.discount | money }}</td>
                    <td class="num strong m-value">{{ i.total | money }}</td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
        }

        <dl>
          <dt>Frete</dt>
          <dd>{{ d.shipping | money }}</dd>
          <dt>Taxas</dt>
          <dd>{{ d.fees | money }}</dd>
          <dt><b>Total no canal</b></dt>
          <dd>
            <b>{{ d.order.total | money }}</b>
          </dd>
          <dt>Pagamento no canal</dt>
          <dd>{{ d.paymentCode ?? 'Não informado' }}</dd>
          @if (d.buyerName) {
            <dt>Comprador</dt>
            <dd>{{ d.buyerName }}</dd>
          }
          @if (d.buyerContact) {
            <dt>Contato</dt>
            <dd>{{ d.buyerContact }}</dd>
          }
          @if (d.buyerAddress) {
            <dt>Entrega</dt>
            <dd>{{ d.buyerAddress }}</dd>
          }
        </dl>

        <div class="row end">
          @if (d.order.status === 'Failed' || d.order.status === 'Rejected') {
            <button uiButton type="button" [busy]="task.busy()" (click)="act('reprocess')">
              Processar de novo
            </button>
          }
          @if (d.order.status === 'AwaitingApproval') {
            <button uiButton type="button" [busy]="task.busy()" (click)="act('approve')">
              Aprovar preço e vender
            </button>
            <button uiButton kind="danger" type="button" [busy]="task.busy()" (click)="reject()">
              Recusar pedido
            </button>
          }
          @if (d.order.status === 'Failed') {
            <button uiButton kind="secondary" type="button" [busy]="task.busy()" (click)="reject()">
              Descartar pedido
            </button>
          }
          @if (d.order.needsReview) {
            <button
              uiButton
              kind="secondary"
              type="button"
              [busy]="task.busy()"
              (click)="act('review')"
            >
              Marcar como conferido
            </button>
          }
        </div>

        <details>
          <summary>O que aconteceu</summary>
          <ol>
            @for (a of d.attempts; track $index) {
              <li>
                <span class="soft">{{ a.createdAt | when }}</span>
                <strong>{{ attempts[a.result] }}</strong>
                <span>{{ a.detail }}</span>
              </li>
            }
          </ol>
        </details>
        <details (toggle)="showPayload($event)">
          <summary>O que o canal enviou</summary>
          <p class="soft">Contém dados do comprador.</p>
          @if (payload(); as text) {
            <pre tabindex="0">{{ text }}</pre>
          }
        </details>
      }
    </div></ui-load
  >`,
  styles: `
    h3 {
      margin-bottom: 8px;
    }
    .issues {
      padding: 14px 16px;
      border: 1px solid var(--line);
      border-radius: 8px;
    }
    .bad-box {
      border-color: var(--red);
      background: var(--red-tint);
    }
    ul,
    ol {
      display: grid;
      gap: 10px;
      margin: 0;
      padding: 0;
      list-style: none;
    }
    li {
      display: grid;
      gap: 2px;
    }
    strong {
      font-weight: 600;
    }
    .links {
      display: flex;
      flex-wrap: wrap;
      gap: 0 16px;
    }
    .links a {
      display: inline-flex;
      align-items: center;
      min-height: 40px;
      font-weight: 500;
    }
    .links:empty {
      display: none;
    }
    .failed > * {
      background: var(--red-tint);
    }
    /* No celular a linha vira um bloco: o destaque é do bloco inteiro, e não de cada pedaço. */
    @media (max-width: 600px) {
      .failed > * {
        background: none;
      }
      tr.failed {
        padding-inline: 10px;
        border-radius: 8px;
        background: var(--red-tint);
      }
    }
    th small {
      display: block;
      font-weight: 400;
    }
    dl {
      display: grid;
      grid-template-columns: auto minmax(0, 1fr);
      gap: 4px 16px;
      margin: 0;
    }
    dt {
      color: var(--soft);
    }
    dd {
      margin: 0;
      overflow-wrap: anywhere;
    }
    summary {
      min-height: 40px;
      padding-top: 8px;
      font-weight: 500;
      cursor: pointer;
    }
    pre {
      max-height: 260px;
      margin: 8px 0 0;
      padding: 12px;
      overflow: auto;
      border-radius: 6px;
      background: var(--bg);
      font-size: 13px;
      white-space: pre-wrap;
      overflow-wrap: anywhere;
    }
  `,
})
export class InboundDetail {
  readonly id = input.required<number>();
  readonly changed = output<void>();
  private readonly service = inject(InboundService);
  private readonly session = inject(Session);
  private readonly confirm = inject(Confirm);
  private readonly toasts = inject(Toasts);
  protected readonly access = inject(Access);
  protected readonly task = createTask();
  protected readonly attempts = ATTEMPTS;
  protected readonly number = numberOf;
  protected readonly payload = signal('');
  protected readonly detail = load(
    () => this.id(),
    (id) => this.service.find(id),
  );

  protected readonly badge = computed(() => badgeOf(this.detail.data()!.order));
  /** Erros e o que precisa de conferência, cada um com as telas que resolvem. */
  protected readonly problems = computed(() => {
    const d = this.detail.data();
    return (d?.issues ?? [])
      .filter((i) => !i.isWarning || d!.order.needsReview)
      .map((i) => ({
        ...i,
        links: shortcuts(i, {
          channelId: d!.order.channelId,
          saleId: d!.order.orderId,
          productName: d!.items.find((item) => item.line === i.line)?.productName,
        }).filter((s) => this.access.can(s.module)),
      }));
  });
  protected readonly notes = computed(() => {
    const d = this.detail.data();
    return d && !d.order.needsReview ? d.issues.filter((i) => i.isWarning) : [];
  });
  protected readonly failed = computed(
    () => new Set(this.problems().flatMap((i) => (i.line === null ? [] : [i.line]))),
  );

  constructor() {
    let timer: ReturnType<typeof setTimeout> | undefined;
    let waiting = false;
    effect(() => {
      clearTimeout(timer);
      const status = this.detail.data()?.order.status;
      if (status === 'Received') {
        waiting = true;
        timer = setTimeout(() => this.detail.reload(), 1_000);
      } else if (waiting && status) {
        waiting = false;
        this.changed.emit();
      }
    });
    inject(DestroyRef).onDestroy(() => clearTimeout(timer));
  }

  protected async act(action: InboundAction, reason?: string): Promise<void> {
    const success = {
      reprocess: 'Pedido mandado para a fila.',
      approve: 'Preço aprovado.',
      reject: 'Pedido recusado.',
      review: 'Pedido conferido.',
    }[action];
    if (
      await this.task.run(
        () => this.service.act(this.id(), action, this.session.current.userId, reason),
        success,
      )
    ) {
      this.detail.reload();
      this.changed.emit();
    }
  }

  protected async reject(): Promise<void> {
    const waiting = this.detail.data()!.order.status === 'AwaitingApproval';
    const reason = await this.confirm.ask({
      title: waiting ? 'Recusar o pedido?' : 'Descartar o pedido?',
      text: 'Ele não vira venda e o estoque não muda. Avise o cliente pelo canal.',
      action: waiting ? 'Recusar pedido' : 'Descartar pedido',
      danger: true,
      reason: 'Motivo',
    });
    if (reason) await this.act('reject', reason);
  }

  /** O corpo original tem dados do comprador: só é buscado quando alguém pede para ver. */
  protected async showPayload(event: Event): Promise<void> {
    if (!(event.target as HTMLDetailsElement).open || this.payload()) return;
    this.service.payload(this.id()).subscribe({
      next: ({ payload }) => this.payload.set(payload),
      error: (error: unknown) => this.toasts.error(messageOf(error)),
    });
  }
}

import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Api, Schema } from '../core/api/api';
import { FORMATS } from '../core/format';
import { load } from '../core/load';
import { Session } from '../core/session';
import { createTask } from '../core/task';
import { CompanySelect } from '../shared/company-select';
import { PickedProduct, Product, ProductSearch } from '../shared/product-search';
import { UI } from '../ui';

type Action = 'send' | 'receive' | 'cancel';
interface Line {
  product: Product;
  quantity: number | null;
}

@Component({
  selector: 'app-transfers',
  imports: [UI, FORMATS, FormsModule, CompanySelect, ProductSearch],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<ui-page-header
      title="Transferências"
      text="O estoque sai da origem no envio e entra no destino no recebimento."
      ><button uiButton type="button" (click)="start()">Nova transferência</button></ui-page-header
    >
    <ui-load [of]="transfers">
      @if (transfers.data(); as list) {
        @if (list.items.length) {
          <div class="scroll">
            <table>
              <thead>
                <tr>
                  <th>Número</th>
                  <th>Data</th>
                  <th>De</th>
                  <th>Para</th>
                  <th>Situação</th>
                  <th><span class="soft">Ações</span></th>
                </tr>
              </thead>
              <tbody>
                @for (t of list.items; track t.id) {
                  <tr>
                    <td>{{ t.id }}</td>
                    <td>{{ t.createdAt | when }}</td>
                    <td>{{ t.fromCompanyName }}</td>
                    <td>{{ t.toCompanyName }}</td>
                    <td><ui-badge [value]="t.status" /></td>
                    <td class="num">
                      <button uiButton kind="quiet" type="button" (click)="opened.set(t.id)">
                        Ver transferência {{ t.id }}
                      </button>
                    </td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
          <ui-pagination [total]="list.totalCount" [size]="size" [(page)]="page" />
        } @else {
          <ui-empty text="Nenhuma transferência entre lojas." />
        }
      }
    </ui-load>
    @if (opened(); as id) {
      <ui-dialog [title]="'Transferência ' + id" [width]="620" (closed)="opened.set(null)"
        ><ui-load [of]="detail">
          @if (detail.data(); as d) {
            <div class="stack">
              <div class="row">
                <ui-badge [value]="d.status" /><span
                  >{{ d.fromCompanyName }} para {{ d.toCompanyName }}</span
                >
              </div>
              <table>
                <thead>
                  <tr>
                    <th>Produto</th>
                    <th class="num">Quantidade</th>
                  </tr>
                </thead>
                <tbody>
                  @for (i of d.items; track i.id) {
                    <tr>
                      <td>{{ i.productName }}</td>
                      <td class="num">{{ i.quantity | qty }}</td>
                    </tr>
                  }
                </tbody>
              </table>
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
                  ><button uiButton type="button" [busy]="task.busy()" (click)="act('send')">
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
        </ui-load></ui-dialog
      >
    }
    @if (creating()) {
      <ui-dialog title="Nova transferência" [width]="680" (closed)="creating.set(false)"
        ><form class="stack" (ngSubmit)="save()">
          <div class="grid">
            <ui-field label="De"><app-company-select [(value)]="from" /></ui-field
            ><ui-field label="Para"><app-company-select [(value)]="to" /></ui-field>
          </div>
          <ui-field label="Adicionar produto"
            ><app-product-search
              label="Produto da transferência"
              [showPrice]="false"
              (picked)="add($event)"
          /></ui-field>
          @if (lines().length) {
            <table>
              <tbody>
                @for (l of lines(); track l.product.id) {
                  <tr>
                    <td>{{ l.product.name }}</td>
                    <td class="q">
                      <ui-number
                        [label]="'Quantidade de ' + l.product.name"
                        [value]="l.quantity"
                        (valueChange)="edit(l, $event)"
                      />
                    </td>
                    <td class="num">
                      <button
                        uiButton
                        kind="quiet"
                        type="button"
                        [attr.aria-label]="'Remover ' + l.product.name"
                        (click)="drop(l)"
                      >
                        Remover
                      </button>
                    </td>
                  </tr>
                }
              </tbody>
            </table>
          }
          <button uiButton [busy]="task.busy()" [disabled]="!valid()">Criar transferência</button>
        </form></ui-dialog
      >
    }`,
  styles: '.q { width: 130px; }',
})
export class Transfers {
  private readonly api = inject(Api);
  private readonly session = inject(Session);
  protected readonly task = createTask();
  protected readonly size = 20;
  protected readonly page = signal(1);
  protected readonly opened = signal<number | null>(null);
  protected readonly creating = signal(false);
  protected readonly from = signal<number | null>(null);
  protected readonly to = signal<number | null>(null);
  protected readonly lines = signal<Line[]>([]);
  protected readonly valid = computed(
    () =>
      this.from() &&
      this.to() &&
      this.from() !== this.to() &&
      this.lines().length > 0 &&
      this.lines().every((l) => (l.quantity ?? 0) > 0),
  );
  protected readonly transfers = load(
    () => ({ Page: this.page(), PageSize: this.size }),
    (query) => this.api.get('/api/StockTransfer', { query }),
  );
  protected readonly detail = load(
    () => this.opened() ?? undefined,
    (id) => this.api.get('/api/StockTransfer/{id}', { path: { id } }),
  );

  protected start(): void {
    this.from.set(this.session.current.companyId);
    this.to.set(null);
    this.lines.set([]);
    this.creating.set(true);
  }
  protected add({ product, quantity }: PickedProduct): void {
    this.lines.update((list) =>
      list.some((l) => l.product.id === product.id)
        ? list
        : [...list, { product, quantity: quantity ?? 1 }],
    );
  }
  protected edit(line: Line, quantity: number | null): void {
    this.lines.update((list) =>
      list.map((l) => (l.product.id === line.product.id ? { ...l, quantity } : l)),
    );
  }
  protected drop(line: Line): void {
    this.lines.update((list) => list.filter((l) => l !== line));
  }

  protected async save(): Promise<void> {
    const body: Schema['CreateStockTransferRequest'] = {
      fromCompanyId: this.from()!,
      toCompanyId: this.to()!,
      userId: this.session.current.userId,
      items: this.lines().map((l) => ({ productId: l.product.id, quantity: l.quantity! })),
    };
    let id = 0;
    if (
      !(await this.task.run(async () => {
        id = (await this.api.post('/api/StockTransfer', { body })).id;
      }, 'Transferência criada. Envie quando a mercadoria sair.'))
    )
      return;
    this.creating.set(false);
    this.transfers.reload();
    this.opened.set(id);
  }

  protected async act(action: Action): Promise<void> {
    const path = { id: this.opened()! },
      body = { userId: this.session.current.userId };
    const calls = {
      send: () => this.api.patch('/api/StockTransfer/{id}/send', { path, body }),
      receive: () => this.api.patch('/api/StockTransfer/{id}/receive', { path, body }),
      cancel: () => this.api.patch('/api/StockTransfer/{id}/cancel', { path }),
    };
    const messages = {
      send: 'Transferência enviada.',
      receive: 'Transferência recebida.',
      cancel: 'Transferência cancelada.',
    };
    if (await this.task.run(calls[action], messages[action])) {
      this.detail.reload();
      this.transfers.reload();
    }
  }
}

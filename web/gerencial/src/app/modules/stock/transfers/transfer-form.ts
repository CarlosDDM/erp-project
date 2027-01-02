import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  output,
  signal,
} from '@angular/core';
import { Session } from '@erp/comum/core/session';
import { createTask } from '@erp/comum/core/task';
import { blockFor, blockMessage } from '@erp/comum/catalog/blocks';
import { inUnits } from '@erp/comum/catalog/packaging';
import { PickedProduct, Product, ProductSearch } from '@erp/comum/catalog/product-search';
import { CompanySelect } from '../../../shared/stores/company-select';
import { UI } from '@erp/comum/ui';
import { TransfersService } from './transfers.service';

interface Line {
  product: Product;
  quantity: number | null;
  note: string | null;
}

@Component({
  selector: 'app-transfer-form',
  imports: [UI, CompanySelect, ProductSearch],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<form class="stack" (submit)="$event.preventDefault(); save()">
    <div class="grid">
      <ui-field label="De"><app-company-select [(value)]="from" /></ui-field
      ><ui-field label="Para"><app-company-select [(value)]="to" /></ui-field>
    </div>
    <ui-field label="Adicionar produto"
      ><app-product-search
        label="Produto da transferência"
        [showPrice]="false"
        [note]="entryNote()"
        (picked)="add($event)"
    /></ui-field>
    @if (lines().length) {
      <table class="list">
        <tbody>
          @for (l of lines(); track l.product.id) {
            <tr>
              <td>
                {{ l.product.name }}
                @if (l.note) {
                  <div class="soft">{{ l.note }}</div>
                }
                @if (warningOf(l); as text) {
                  <div class="bad strong" role="alert">{{ text }}</div>
                }
              </td>
              <td class="q" data-label="Quantidade">
                <ui-number
                  [label]="'Quantidade de ' + l.product.name"
                  [value]="l.quantity"
                  (valueChange)="edit(l, $event)"
                />
              </td>
              <td class="num m-menu">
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
  </form>`,
  styles: '.q { width: 130px; } @media (max-width: 600px) { .q ui-number { width: 130px; } }',
})
export class TransferForm {
  readonly created = output<number>();
  private readonly transfersService = inject(TransfersService);
  private readonly session = inject(Session);
  protected readonly task = createTask();
  protected readonly from = signal<number | null>(this.session.current.companyId);
  protected readonly to = signal<number | null>(null);
  protected readonly lines = signal<Line[]>([]);
  protected readonly valid = computed(
    () =>
      this.from() &&
      this.to() &&
      this.from() !== this.to() &&
      this.lines().length > 0 &&
      this.lines().every((l) => (l.quantity ?? 0) > 0 && !this.warningOf(l)),
  );
  protected readonly entryNote = computed(() => {
    const to = this.to();
    return (product: Product) => (blockFor(product, 'StockEntry', to) ? 'Entrada bloqueada' : null);
  });

  protected warningOf(line: Line): string | null {
    const block = blockFor(line.product, 'StockEntry', this.to());
    return block ? blockMessage(line.product, block, 'na loja de destino') : null;
  }

  protected add({ product, quantity: typed }: PickedProduct): void {
    const { quantity, note } = inUnits(product, typed);
    this.lines.update((list) =>
      list.some((l) => l.product.id === product.id)
        ? list
        : [...list, { product, quantity: quantity ?? 1, note }],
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
    const body = {
      fromCompanyId: this.from()!,
      toCompanyId: this.to()!,
      userId: this.session.current.userId,
      items: this.lines().map((l) => ({ productId: l.product.id, quantity: l.quantity! })),
    };
    await this.task.run(
      async () => this.created.emit((await this.transfersService.create(body)).id),
      'Transferência criada. Envie quando a mercadoria sair.',
    );
  }
}

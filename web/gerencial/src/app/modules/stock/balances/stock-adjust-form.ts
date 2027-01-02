import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  output,
  signal,
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Session } from '@erp/comum/core/session';
import { createTask } from '@erp/comum/core/task';
import { blockFor, blockMessage } from '@erp/comum/catalog/blocks';
import { inUnits } from '@erp/comum/catalog/packaging';
import { PickedProduct, Product, ProductSearch } from '@erp/comum/catalog/product-search';
import { UI } from '@erp/comum/ui';
import { StockService } from './stock.service';

@Component({
  selector: 'app-stock-adjust-form',
  imports: [UI, FormsModule, ProductSearch],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<form class="stack" (ngSubmit)="save()">
    <p class="soft">O ajuste vale para {{ session.current.companyName }}.</p>
    @if (product(); as p) {
      <p>
        <b>{{ p.name }}</b>
        <button uiButton kind="quiet" type="button" (click)="product.set(null)">Trocar</button>
      </p>
      @if (note(); as text) {
        <p class="soft">{{ text }}</p>
      }
    } @else {
      <ui-field label="Produto"
        ><app-product-search
          label="Produto do ajuste"
          [showPrice]="false"
          [note]="entryNote"
          (picked)="pick($event)"
      /></ui-field>
    }
    <div class="row">
      <label class="check"
        ><input type="radio" name="dir" [value]="1" [(ngModel)]="direction" /> Entrada</label
      ><label class="check"
        ><input type="radio" name="dir" [value]="-1" [(ngModel)]="direction" /> Saída</label
      >
    </div>
    @if (warning()) {
      <p class="bad strong" role="alert">{{ warning() }}</p>
    }
    <div class="grid">
      <ui-field label="Quantidade"
        ><ui-number testId="ajuste-quantidade" [(value)]="quantity"
      /></ui-field>
      @if (direction() > 0) {
        <ui-field label="Custo por unidade" hint="Informe na contagem inicial."
          ><ui-money testId="ajuste-custo" [(value)]="cost"
        /></ui-field>
      }
    </div>
    <ui-field label="Motivo"><input name="reason" maxlength="500" [(ngModel)]="reason" /></ui-field
    ><button uiButton [busy]="task.busy()" [disabled]="!valid()">Salvar ajuste</button>
  </form>`,
})
export class StockAdjustForm {
  readonly saved = output<void>();
  private readonly stockService = inject(StockService);
  protected readonly session = inject(Session);
  protected readonly task = createTask();
  protected readonly product = signal<Product | null>(null);
  protected readonly direction = signal<1 | -1>(1);
  protected readonly quantity = signal<number | null>(null);
  protected readonly cost = signal<number | null>(null);
  protected readonly reason = signal('');
  protected readonly note = signal<string | null>(null);

  protected pick({ product, quantity }: PickedProduct): void {
    const read = inUnits(product, quantity);
    this.note.set(read.note);
    if (read.note) this.quantity.set(read.quantity);
    this.product.set(product);
  }
  protected readonly warning = computed(() => {
    const product = this.product();
    const block = product && blockFor(product, 'StockEntry', this.session.companyId());
    if (!block || this.direction() < 0) return null;
    return `${blockMessage(product, block)} Para dar baixa, escolha Saída.`;
  });
  protected readonly valid = computed(
    () =>
      this.product() !== null &&
      !this.warning() &&
      (this.quantity() ?? 0) > 0 &&
      this.reason().trim() !== '',
  );
  protected readonly entryNote = (product: Product): string | null =>
    blockFor(product, 'StockEntry', this.session.companyId()) ? 'Entrada bloqueada' : null;

  protected async save(): Promise<void> {
    const { companyId, userId } = this.session.current;
    const body = {
      companyId,
      userId,
      productId: this.product()!.id,
      quantity: this.quantity()! * this.direction(),
      reason: this.reason().trim(),
      unitCost: this.direction() > 0 ? this.cost() : null,
    };
    if (await this.task.run(() => this.stockService.adjust(body), 'Estoque ajustado.'))
      this.saved.emit();
  }
}

import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { FORMATS } from '../../core/format';
import { Session } from '../../core/session';
import { createTask } from '../../core/task';
import { blockFor, blockMessage } from '../../shared/catalog/blocks';
import { PickedProduct, Product, ProductSearch } from '../../shared/catalog/product-search';
import { CompanySelect } from '../../shared/stores/company-select';
import { Lookups } from '../../shared/stores/lookups';
import { UI } from '../../ui';
import { PurchaseItem, PurchaseLine, lineCost } from './purchase-line';
import { PurchasesService } from './purchases.service';

@Component({
  selector: 'app-purchase-form',
  imports: [UI, FORMATS, FormsModule, RouterLink, CompanySelect, ProductSearch, PurchaseLine],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<ui-page-header
      title="Registrar compra"
      text="Os itens entram no estoque da loja e atualizam o custo médio."
      ><a uiButton kind="secondary" routerLink="/estoque/compras"
        >Voltar às compras</a
      ></ui-page-header
    >
    <ui-panel box
      ><form class="stack" (ngSubmit)="save()">
        <div class="grid">
          <ui-field label="Loja"><app-company-select [(value)]="company" /></ui-field>
          <ui-field label="Fornecedor"
            ><select name="supplier" [(ngModel)]="supplier">
              <option [ngValue]="null">Escolha o fornecedor</option>
              @for (s of suppliers.data(); track s.id) {
                <option [ngValue]="s.id">{{ s.name }}</option>
              }
            </select></ui-field
          >
        </div>
        <ui-field label="Adicionar produto"
          ><app-product-search
            label="Produto da compra"
            [showPrice]="false"
            [note]="entryNote()"
            (picked)="add($event)"
        /></ui-field>
        @for (l of lines(); track l.product.id) {
          <app-purchase-line
            [item]="l"
            [position]="$index"
            [warning]="warningOf(l)"
            (changed)="edit(l, $event)"
            (removed)="drop(l)"
          />
        }
        @if (lines().length) {
          <p class="soft">
            Desconto, frete e impostos são da linha inteira. Impostos somados: IPI e ICMS-ST.
            Recuperáveis: créditos de ICMS, PIS e COFINS.
          </p>
        }
        <div class="row">
          <button uiButton [busy]="task.busy()" [disabled]="!valid()">
            Registrar compra de {{ total() | money }}
          </button>
        </div>
      </form></ui-panel
    >`,
})
export class PurchaseForm {
  private readonly purchasesService = inject(PurchasesService);
  private readonly router = inject(Router);
  private readonly session = inject(Session);
  protected readonly task = createTask();
  protected readonly suppliers = inject(Lookups).suppliers();
  protected readonly company = signal<number | null>(this.session.current.companyId);
  protected readonly supplier = signal<number | null>(null);
  protected readonly lines = signal<PurchaseItem[]>([]);
  protected readonly total = computed(() =>
    this.lines().reduce((sum, l) => sum + lineCost(l).real, 0),
  );
  protected readonly valid = computed(
    () =>
      this.company() &&
      this.supplier() &&
      this.lines().length > 0 &&
      this.lines().every(
        (l) =>
          !this.warningOf(l) &&
          (l.quantity ?? 0) > 0 &&
          (l.unitPrice ?? 0) > 0 &&
          lineCost(l).net > 0,
      ),
  );
  protected readonly entryNote = computed(() => {
    const company = this.company();
    return (product: Product) =>
      blockFor(product, 'StockEntry', company) ? 'Entrada bloqueada' : null;
  });

  protected warningOf(line: PurchaseItem): string | null {
    const block = blockFor(line.product, 'StockEntry', this.company());
    return block ? `${blockMessage(line.product, block)} Remova o item para registrar.` : null;
  }

  protected add({ product, quantity }: PickedProduct): void {
    this.lines.update((list) =>
      list.some((l) => l.product.id === product.id)
        ? list
        : [
            ...list,
            {
              product,
              quantity,
              unitPrice: null,
              discount: null,
              freight: null,
              addedTaxes: null,
              recoverableTaxes: null,
            },
          ],
    );
  }
  protected edit(line: PurchaseItem, change: Partial<PurchaseItem>): void {
    this.lines.update((list) =>
      list.map((l) => (l.product.id === line.product.id ? { ...l, ...change } : l)),
    );
  }
  protected drop(line: PurchaseItem): void {
    this.lines.update((list) => list.filter((l) => l !== line));
  }

  protected async save(): Promise<void> {
    const items = this.lines().map((l) => ({
      productId: l.product.id,
      quantity: l.quantity!,
      unitPrice: l.unitPrice!,
      discount: l.discount ?? 0,
      freight: l.freight ?? 0,
      addedTaxes: l.addedTaxes ?? 0,
      recoverableTaxes: l.recoverableTaxes ?? 0,
    }));
    const body = {
      companyId: this.company()!,
      supplierId: this.supplier()!,
      userId: this.session.current.userId,
      items,
    };
    if (await this.task.run(() => this.purchasesService.create(body), 'Compra registrada.'))
      void this.router.navigateByUrl('/estoque/compras');
  }
}

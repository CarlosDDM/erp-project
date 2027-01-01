import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { Api } from '../core/api/api';
import { FORMATS } from '../core/format';
import { Session } from '../core/session';
import { createTask } from '../core/task';
import { CompanySelect } from '../shared/company-select';
import { Lookups } from '../shared/lookups';
import { PickedProduct, Product, ProductSearch } from '../shared/product-search';
import { UI } from '../ui';

interface Line {
  product: Product;
  quantity: number | null;
  unitPrice: number | null;
  discount: number | null;
  freight: number | null;
  addedTaxes: number | null;
  recoverableTaxes: number | null;
}
type Cost = 'unitPrice' | 'discount' | 'freight' | 'addedTaxes' | 'recoverableTaxes';

/** Custo da linha, com a mesma conta da API. */
export function lineCost(l: Omit<Line, 'product'>): { real: number; net: number } {
  const real =
    Math.round((l.quantity ?? 0) * (l.unitPrice ?? 0) * 100) / 100 -
    (l.discount ?? 0) +
    (l.freight ?? 0) +
    (l.addedTaxes ?? 0);
  return { real, net: real - (l.recoverableTaxes ?? 0) };
}

@Component({
  selector: 'app-purchase-form',
  imports: [UI, FORMATS, FormsModule, RouterLink, CompanySelect, ProductSearch],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<ui-page-header
      title="Registrar compra"
      text="Os itens entram no estoque da loja e atualizam o custo médio."
      ><a uiButton kind="secondary" routerLink="/admin/compras"
        >Voltar às compras</a
      ></ui-page-header
    >
    <form class="stack" (ngSubmit)="save()">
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
        ><app-product-search label="Produto da compra" [showPrice]="false" (picked)="add($event)"
      /></ui-field>
      @for (l of lines(); track l.product.id) {
        <fieldset>
          <legend>{{ l.product.name }}</legend>
          <div class="line">
            <ui-field label="Quantidade"
              ><ui-number
                [testId]="'qtd-' + $index"
                [value]="l.quantity"
                (valueChange)="edit(l, { quantity: $event })"
            /></ui-field>
            @for (c of costs; track c.key) {
              <ui-field [label]="c.label"
                ><ui-money
                  [testId]="c.key + '-' + position(l)"
                  [value]="l[c.key]"
                  (valueChange)="edit(l, set(c.key, $event))"
              /></ui-field>
            }
          </div>
          <div class="row sum">
            <span
              >Custo real <b>{{ cost(l).real | money }}</b></span
            ><span
              >Custo líquido <b>{{ cost(l).net | money }}</b></span
            ><button
              uiButton
              kind="quiet"
              type="button"
              [attr.aria-label]="'Remover ' + l.product.name"
              (click)="drop(l)"
            >
              Remover
            </button>
          </div>
        </fieldset>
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
    </form>`,
  styles: `
    fieldset {
      margin: 0;
      padding: 12px 16px 8px;
      border: 1px solid var(--line);
      border-radius: 4px;
    }
    legend {
      padding: 0 8px;
      font-weight: 600;
    }
    .line {
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(150px, 1fr));
      gap: 12px;
      align-items: end;
    }
    .sum {
      margin-top: 8px;
      gap: 24px;
    }
    .sum button {
      margin-left: auto;
    }
  `,
})
export class PurchaseForm {
  private readonly api = inject(Api);
  private readonly router = inject(Router);
  private readonly session = inject(Session);
  protected readonly task = createTask();
  protected readonly suppliers = inject(Lookups).suppliers();
  protected readonly company = signal<number | null>(this.session.current.companyId);
  protected readonly supplier = signal<number | null>(null);
  protected readonly lines = signal<Line[]>([]);
  protected readonly cost = lineCost;
  protected readonly costs: { key: Cost; label: string }[] = [
    { key: 'unitPrice', label: 'Preço unitário' },
    { key: 'discount', label: 'Desconto' },
    { key: 'freight', label: 'Frete' },
    { key: 'addedTaxes', label: 'Impostos somados' },
    { key: 'recoverableTaxes', label: 'Impostos recuperáveis' },
  ];
  protected readonly total = computed(() =>
    this.lines().reduce((sum, l) => sum + lineCost(l).real, 0),
  );
  protected readonly valid = computed(
    () =>
      this.company() &&
      this.supplier() &&
      this.lines().length > 0 &&
      this.lines().every(
        (l) => (l.quantity ?? 0) > 0 && (l.unitPrice ?? 0) > 0 && lineCost(l).net > 0,
      ),
  );

  protected position(line: Line): number {
    return this.lines().indexOf(line);
  }
  protected set(key: Cost, value: number | null): Partial<Line> {
    return { [key]: value };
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
  protected edit(line: Line, change: Partial<Line>): void {
    this.lines.update((list) =>
      list.map((l) => (l.product.id === line.product.id ? { ...l, ...change } : l)),
    );
  }
  protected drop(line: Line): void {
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
    if (await this.task.run(() => this.api.post('/api/Purchase', { body }), 'Compra registrada.'))
      void this.router.navigateByUrl('/admin/compras');
  }
}

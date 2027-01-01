import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
  linkedSignal,
  signal,
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { Observable, forkJoin, of } from 'rxjs';
import { Schema } from '../../core/api/api';
import { ProductsService } from './products.service';
import { PricingService } from './pricing.service';
import { FORMATS } from '../../core/format';
import { load } from '../../core/load';
import { Session } from '../../core/session';
import { createTask } from '../../core/task';
import { CategorySelect } from '../../shared/catalog/category-select';
import { UI } from '../../ui';
import { Confirm } from '../../ui/confirm';
import { ProductImage } from './product-image';
import { ProductPricing } from './product-pricing';

interface Found {
  product: Schema['ProductResponse'] | null;
  pricing: Schema['PricingResponse'] | null;
}

/** Cadastro e edição. `id` vem do endereço; "novo" abre o cadastro em branco. */
@Component({
  selector: 'app-product-form',
  imports: [UI, FORMATS, FormsModule, RouterLink, CategorySelect, ProductPricing, ProductImage],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<ui-load [of]="found"
    ><ui-page-header [title]="product()?.name ?? 'Novo produto'"
      ><a uiButton kind="secondary" routerLink="/backoffice/produtos"
        >Voltar aos produtos</a
      ></ui-page-header
    >
    <div class="cols">
      <ui-panel
        ><form class="stack" (ngSubmit)="save()">
          <div class="grid">
            <ui-field class="wide" label="Nome"
              ><input name="name" maxlength="100" [(ngModel)]="name"
            /></ui-field>
            <ui-field label="Marca"
              ><input name="brand" maxlength="50" [(ngModel)]="brand"
            /></ui-field>
            <ui-field label="Código de barras" hint="De 8 a 20 números."
              ><input name="barcode" inputmode="numeric" maxlength="20" [(ngModel)]="barcode"
            /></ui-field>
            <ui-field label="Vendido por"
              ><select name="type" [(ngModel)]="type">
                @for (t of types; track t) {
                  <option [ngValue]="t">{{ t | label }}</option>
                }
              </select></ui-field
            >
            <ui-field label="Categoria"
              ><app-category-select empty="Sem categoria" [(value)]="category"
            /></ui-field>
            @if (product()) {
              <ui-field label="Markup próprio (%)" hint="Vazio herda da categoria."
                ><ui-number [decimals]="2" testId="markup" [(value)]="markup"
              /></ui-field>
            } @else {
              <ui-field label="Preço para todas as lojas"
                ><ui-money testId="preco" [(value)]="price"
              /></ui-field>
            }
          </div>
          <div class="row">
            <button uiButton [busy]="task.busy()" [disabled]="!name().trim()">
              Salvar produto
            </button>
            @if (product()) {
              <button uiButton kind="quiet" type="button" (click)="remove()">
                Excluir produto
              </button>
            }
          </div>
        </form></ui-panel
      >
      @if (product(); as p) {
        <aside class="stack">
          @if (pricing(); as price) {
            <app-product-pricing [pricing]="price" (changed)="found.reload()" />
          }
          <app-product-image [product]="p" (changed)="found.reload()" />
        </aside>
      }</div
  ></ui-load>`,
  styles:
    '.cols { display: grid; grid-template-columns: minmax(0, 1.5fr) minmax(300px, 1fr); gap: 20px; align-items: start; } @media (max-width: 1080px) { .cols { grid-template-columns: 1fr; } }',
})
export class ProductForm {
  readonly id = input.required<string>();
  private readonly productsService = inject(ProductsService);
  private readonly pricingService = inject(PricingService);
  private readonly router = inject(Router);
  private readonly confirm = inject(Confirm);
  private readonly session = inject(Session);
  protected readonly task = createTask();
  protected readonly types: Schema['ProductType'][] = ['Unit', 'Kg', 'Lt'];

  protected readonly found = load(
    () => this.id(),
    (id): Observable<Found> => {
      if (id === 'novo') return of({ product: null, pricing: null });
      const companyId = this.session.current.companyId;
      return forkJoin({
        product: this.productsService.find(+id, { companyId }),
        pricing: this.pricingService.find(+id, { companyId }),
      });
    },
  );
  protected readonly product = computed(() => this.found.data()?.product ?? null);
  protected readonly pricing = computed(() => this.found.data()?.pricing ?? null);

  protected readonly name = linkedSignal(() => this.product()?.name ?? '');
  protected readonly brand = linkedSignal(() => this.product()?.brand ?? '');
  protected readonly barcode = linkedSignal(() => this.product()?.barcode ?? '');
  protected readonly type = linkedSignal<Schema['ProductType']>(
    () => this.product()?.type ?? 'Unit',
  );
  protected readonly category = linkedSignal<number | null>(
    () => this.product()?.categoryId ?? null,
  );
  protected readonly ownMarkup = computed(() =>
    this.pricing()?.targetMarkupSource === 'Product' ? this.pricing()!.targetMarkupPercent : null,
  );
  protected readonly markup = linkedSignal<number | null>(() => this.ownMarkup());
  protected readonly price = signal<number | null>(null);

  protected async save(): Promise<void> {
    const body = {
      name: this.name().trim(),
      type: this.type(),
      brand: this.brand().trim() || null,
      barcode: this.barcode().trim() || null,
    };
    const current = this.product();

    if (!current) {
      await this.task.run(async () => {
        const created = await this.productsService.create({ ...body, categoryId: this.category() });
        // O produto já existe: se o preço falhar, a edição abre para tentar de novo.
        try {
          if (this.price())
            await this.pricingService.setPrice({
              productId: created.id,
              price: this.price()!,
              companyId: null,
            });
        } finally {
          await this.router.navigate(['/backoffice/produtos', created.id]);
        }
      }, 'Produto cadastrado.');
      return;
    }

    const path = { id: current.id };
    const ok = await this.task.run(async () => {
      await this.productsService.update(path.id, body);
      if (this.category() !== (current.categoryId ?? null))
        await this.productsService.setCategory(path.id, { categoryId: this.category() });
      if (this.markup() !== this.ownMarkup())
        await this.productsService.setMarkup(path.id, { markupPercent: this.markup() });
    }, 'Produto salvo.');
    if (ok) this.found.reload();
  }

  protected async remove(): Promise<void> {
    if (
      !(await this.confirm.ask({
        title: `Excluir ${this.product()!.name}?`,
        text: 'O produto some das buscas e do PDV. As vendas já feitas continuam nos relatórios.',
        action: 'Excluir produto',
        danger: true,
      }))
    )
      return;
    if (await this.task.run(() => this.productsService.remove(+this.id()), 'Produto excluído.'))
      void this.router.navigateByUrl('/backoffice/produtos');
  }
}

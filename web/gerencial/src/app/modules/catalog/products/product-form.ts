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
import { Observable, of } from 'rxjs';
import type { Schema } from '../../../core/api/api';
import { ProductsService } from './products.service';
import { FORMATS } from '@erp/comum/core/format';
import { load } from '@erp/comum/core/load';
import { Session } from '@erp/comum/core/session';
import { createTask } from '@erp/comum/core/task';
import { CategorySelect } from '../../../shared/catalog/category-select';
import { UI } from '@erp/comum/ui';
import { Confirm } from '@erp/comum/ui/confirm';
import { ProductImage } from './product-image';
import { ProductPackaging } from './product-packaging';
import { ProductPrice } from './product-price';

/** Cadastro e edição. `id` vem do endereço; "novo" abre o cadastro em branco. */
@Component({
  selector: 'app-product-form',
  imports: [
    UI,
    FORMATS,
    FormsModule,
    RouterLink,
    CategorySelect,
    ProductPrice,
    ProductImage,
    ProductPackaging,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<ui-load [of]="found"
    ><ui-page-header [title]="product()?.name ?? 'Novo produto'"
      ><a uiButton kind="secondary" routerLink="/catalogo/produtos"
        >Voltar aos produtos</a
      ></ui-page-header
    >
    <div class="cols">
      <ui-panel box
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
            @if (!product()) {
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
              <button uiButton kind="quiet" type="button" class="bad" (click)="remove()">
                Excluir produto
              </button>
            }
          </div>
        </form></ui-panel
      >
      @if (product(); as p) {
        <aside class="stack">
          <app-product-price [price]="p.currentPrice?.price ?? null" />
          @if (p.type === 'Unit') {
            <app-product-packaging [product]="p" (changed)="found.reload()" />
          }
          <app-product-image [product]="p" (changed)="found.reload()" />
        </aside>
      }</div
  ></ui-load>`,
  styles:
    'button.bad { color: var(--red); } .cols { display: grid; grid-template-columns: minmax(0, 1.5fr) minmax(300px, 1fr); gap: 20px; align-items: start; } @media (max-width: 1080px) { .cols { grid-template-columns: 1fr; } }',
})
export class ProductForm {
  readonly id = input.required<string>();
  private readonly productsService = inject(ProductsService);
  private readonly router = inject(Router);
  private readonly confirm = inject(Confirm);
  private readonly session = inject(Session);
  protected readonly task = createTask();
  protected readonly types: Schema['ProductType'][] = ['Unit', 'Kg', 'Lt'];

  protected readonly found = load(
    () => this.id(),
    (id): Observable<Schema['ProductResponse'] | null> =>
      id === 'novo'
        ? of(null)
        : this.productsService.find(+id, { companyId: this.session.current.companyId }),
  );
  protected readonly product = computed(() => this.found.data() ?? null);

  protected readonly name = linkedSignal(() => this.product()?.name ?? '');
  protected readonly brand = linkedSignal(() => this.product()?.brand ?? '');
  protected readonly barcode = linkedSignal(() => this.product()?.barcode ?? '');
  protected readonly type = linkedSignal<Schema['ProductType']>(
    () => this.product()?.type ?? 'Unit',
  );
  protected readonly category = linkedSignal<number | null>(
    () => this.product()?.categoryId ?? null,
  );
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
            await this.productsService.setFirstPrice({
              productId: created.id,
              price: this.price()!,
              companyId: null,
            });
        } finally {
          await this.router.navigate(['/catalogo/produtos', created.id]);
        }
      }, 'Produto cadastrado.');
      return;
    }

    const path = { id: current.id };
    const ok = await this.task.run(async () => {
      await this.productsService.update(path.id, body);
      if (this.category() !== (current.categoryId ?? null))
        await this.productsService.setCategory(path.id, { categoryId: this.category() });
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
      void this.router.navigateByUrl('/catalogo/produtos');
  }
}

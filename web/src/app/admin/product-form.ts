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
import { Api, Schema } from '../core/api/api';
import { FORMATS } from '../core/format';
import { load } from '../core/load';
import { Session } from '../core/session';
import { createTask } from '../core/task';
import { CategorySelect } from '../shared/category-select';
import { UI } from '../ui';
import { Confirm } from '../ui/confirm';
import { PriceForm } from './price-form';

interface Found {
  product: Schema['ProductResponse'] | null;
  pricing: Schema['PricingResponse'] | null;
}

/** Cadastro e edição. `id` vem do endereço; "novo" abre o cadastro em branco. */
@Component({
  selector: 'app-product-form',
  imports: [UI, FORMATS, FormsModule, RouterLink, CategorySelect, PriceForm],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<ui-load [of]="found"
      ><ui-page-header [title]="product()?.name ?? 'Novo produto'"
        ><a uiButton kind="secondary" routerLink="/admin/produtos"
          >Voltar aos produtos</a
        ></ui-page-header
      >
      <div class="cols">
        <form class="stack" (ngSubmit)="save()">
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
        </form>
        @if (product(); as p) {
          <aside class="stack">
            <section>
              <h2>Preço em {{ session.current.companyName }}</h2>
              <dl>
                <div>
                  <dt>Preço atual</dt>
                  <dd>{{ pricing()?.currentPrice | money }}</dd>
                </div>
                <div>
                  <dt>Custo real</dt>
                  <dd>{{ pricing()?.realCost | money }}</dd>
                </div>
                <div>
                  <dt>Custo líquido</dt>
                  <dd>{{ pricing()?.netCost | money }}</dd>
                </div>
                <div>
                  <dt>Margem</dt>
                  <dd>{{ pricing()?.currentMarginPercent | pct }}</dd>
                </div>
                <div>
                  <dt>Recomendado</dt>
                  <dd>{{ pricing()?.recommendedPrice | money }}</dd>
                </div>
              </dl>
              <button uiButton kind="secondary" type="button" (click)="changing.set(true)">
                Mudar preço
              </button>
            </section>
            <section>
              <h2>Imagem</h2>
              @if (p.imageUrl) {
                <img [src]="p.imageUrl" [alt]="p.name" />
              }
              <ui-field label="Enviar imagem"
                ><input type="file" accept="image/*" (change)="upload($event)"
              /></ui-field>
            </section>
          </aside>
        }</div
    ></ui-load>
    @if (changing()) {
      <ui-dialog title="Mudar preço" [width]="420" (closed)="changing.set(false)"
        ><app-price-form
          [productId]="+id()"
          [current]="pricing()?.currentPrice"
          [recommended]="pricing()?.recommendedPrice"
          (saved)="changing.set(false); found.reload()"
      /></ui-dialog>
    }`,
  styles: `
    .cols {
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(min(100%, 320px), 1fr));
      gap: 40px;
      align-items: start;
    }
    dl {
      margin: 12px 0;
    }
    dl div {
      display: flex;
      justify-content: space-between;
      padding: 6px 0;
      border-bottom: 1px solid var(--line);
    }
    dd {
      margin: 0;
      font-weight: 600;
    }
    img {
      display: block;
      max-width: 220px;
      max-height: 220px;
      margin: 12px 0;
    }
    aside section + section {
      margin-top: 12px;
    }
  `,
})
export class ProductForm {
  readonly id = input.required<string>();
  private readonly api = inject(Api);
  private readonly router = inject(Router);
  private readonly confirm = inject(Confirm);
  protected readonly session = inject(Session);
  protected readonly task = createTask();
  protected readonly types: Schema['ProductType'][] = ['Unit', 'Kg', 'Lt'];

  protected readonly found = load(
    () => this.id(),
    (id): Observable<Found> => {
      if (id === 'novo') return of({ product: null, pricing: null });
      const companyId = this.session.current.companyId;
      return forkJoin({
        product: this.api.get('/api/Product/{id}', { path: { id: +id }, query: { companyId } }),
        pricing: this.api.get('/api/Pricing/{productId}', {
          path: { productId: +id },
          query: { companyId },
        }),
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
  protected readonly changing = signal(false);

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
        const created = await this.api.post('/api/Product', {
          body: { ...body, categoryId: this.category() },
        });
        // O produto já existe: se o preço falhar, a edição abre para tentar de novo.
        try {
          if (this.price())
            await this.api.post('/api/SellingPrice', {
              body: { productId: created.id, price: this.price()!, companyId: null },
            });
        } finally {
          await this.router.navigate(['/admin/produtos', created.id]);
        }
      }, 'Produto cadastrado.');
      return;
    }

    const path = { id: current.id };
    const ok = await this.task.run(async () => {
      await this.api.put('/api/Product/{id}', { path, body });
      if (this.category() !== (current.categoryId ?? null))
        await this.api.put('/api/Product/{id}/category', {
          path,
          body: { categoryId: this.category() },
        });
      if (this.markup() !== this.ownMarkup())
        await this.api.put('/api/Product/{id}/markup', {
          path,
          body: { markupPercent: this.markup() },
        });
    }, 'Produto salvo.');
    if (ok) this.found.reload();
  }

  protected async upload(event: Event): Promise<void> {
    const field = event.target as HTMLInputElement;
    const file = field.files?.[0];
    if (
      file &&
      (await this.task.run(() => this.api.uploadProductImage(+this.id(), file), 'Imagem enviada.'))
    )
      this.found.reload();
    field.value = '';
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
    if (
      await this.task.run(
        () => this.api.delete('/api/Product/{id}', { path: { id: +this.id() } }),
        'Produto excluído.',
      )
    )
      void this.router.navigateByUrl('/admin/produtos');
  }
}

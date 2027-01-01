import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import type { Schema } from '../../core/api/api';
import { FORMATS } from '../../core/format';
import { load } from '../../core/load';
import { Session } from '../../core/session';
import { BlockType } from '../../shared/catalog/blocks';
import { CategorySelect } from '../../shared/catalog/category-select';
import { DepartmentTag } from '../../shared/catalog/department-tag';
import { departmentIndex } from '../../shared/catalog/departments';
import type { Product } from '../../shared/catalog/product-search';
import { Lookups } from '../../shared/stores/lookups';
import { UI } from '../../ui';
import { ProductThumb } from '../../ui/product-thumb';
import { blockBadge } from './block-badge';
import { ProductBlocks } from './product-blocks';
import { ProductsService } from './products.service';

@Component({
  selector: 'app-products',
  imports: [
    UI,
    FORMATS,
    FormsModule,
    RouterLink,
    CategorySelect,
    DepartmentTag,
    ProductThumb,
    ProductBlocks,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<ui-page-header title="Produtos" [text]="count()"
      ><a uiButton routerLink="/catalogo/produtos/novo">Novo produto</a></ui-page-header
    >
    <ui-filters>
      <ui-search
        label="Buscar produto"
        placeholder="Nome, marca ou código de barras"
        [value]="search()"
        (valueChange)="search.set($event); page.set(1)"
      />
      <ui-field label="Categoria"
        ><app-category-select
          empty="Departamento"
          [value]="category()"
          (valueChange)="category.set($event); page.set(1)"
      /></ui-field>
      <ui-field label="Bloqueio"
        ><select [ngModel]="blocked()" (ngModelChange)="blocked.set($event); page.set(1)">
          <option [ngValue]="null">Situação</option>
          <option ngValue="Sale">Com venda bloqueada</option>
          <option ngValue="StockEntry">Com entrada bloqueada</option>
        </select></ui-field
      >
    </ui-filters>
    <ui-load [of]="products">
      @if (products.data(); as list) {
        @if (list.items.length) {
          <div class="box">
            <table class="list">
              <thead>
                <tr>
                  <th>Produto</th>
                  <th class="c-extra">Código de barras</th>
                  <th>Departamento</th>
                  <th class="c-extra">Vendido por</th>
                  <th class="num">Preço</th>
                  <th class="num">Saldo</th>
                  <th>Situação</th>
                  <th><span class="sr-only">Ações</span></th>
                </tr>
              </thead>
              <tbody>
                @for (p of list.items; track p.id) {
                  <tr uiRow>
                    <th class="m-title">
                      <span class="item"
                        ><ui-product-thumb [image]="p.imageUrl" /><span
                          ><a data-open [routerLink]="['/catalogo/produtos', p.id]">{{ p.name }}</a>
                          @if (p.brand) {
                            <small class="soft">{{ p.brand }}</small>
                          }
                        </span></span
                      >
                    </th>
                    <td class="soft m-hide c-extra">{{ p.barcode ?? '–' }}</td>
                    <td class="m-sub"><app-department [department]="department(p)" /></td>
                    <td class="m-hide c-extra">{{ p.type | label }}</td>
                    <td class="num strong m-value">
                      @if (p.currentPrice) {
                        {{ p.currentPrice.price | money }}
                      } @else {
                        <span class="bad">Sem preço</span>
                      }
                    </td>
                    <td
                      class="num"
                      data-label="Saldo"
                      [class.bad]="p.stockQuantity === 0"
                      [class.strong]="p.stockQuantity === 0"
                    >
                      {{ p.stockQuantity | qty }}
                    </td>
                    <td class="m-tag">
                      @if (badge(p); as text) {
                        <ui-badge tone="bad" lock [text]="text" />
                      }
                    </td>
                    <td class="num m-menu">
                      <ui-menu [label]="'Mais ações de ' + p.name">
                        <a role="menuitem" [routerLink]="['/catalogo/produtos', p.id]">Editar</a>
                        <button role="menuitem" type="button" (click)="blocking.set(p)">
                          Bloquear
                        </button>
                      </ui-menu>
                    </td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
          <ui-pagination [total]="list.totalCount" [size]="size" [(page)]="page" />
        } @else {
          <ui-empty
            [text]="
              search() || category() || blocked()
                ? 'Nenhum produto com esse filtro.'
                : 'Nenhum produto cadastrado.'
            "
          />
        }
      }
    </ui-load>
    @if (blocking(); as p) {
      <ui-dialog [title]="'Bloqueios: ' + p.name" (closed)="blocking.set(null)"
        ><app-product-blocks [product]="p" (saved)="blockSaved()"
      /></ui-dialog>
    }`,
  styles: 'small { display: block; font-size: 13px; font-weight: 400; }',
})
export class Products {
  private readonly productsService = inject(ProductsService);
  private readonly session = inject(Session);
  private readonly tree = inject(Lookups).categories();
  protected readonly size = 20;
  protected readonly search = signal('');
  protected readonly category = signal<number | null>(null);
  protected readonly page = signal(1);
  protected readonly blocked = signal<BlockType | null>(null);
  protected readonly blocking = signal<Product | null>(null);
  protected readonly badge = blockBadge;
  private readonly departments = computed(() => departmentIndex(this.tree.data() ?? []));
  protected readonly products = load(
    () => ({
      Page: this.page(),
      PageSize: this.size,
      CompanyId: this.session.companyId(),
      Search: this.search(),
      CategoryId: this.category() ?? undefined,
      Blocked: this.blocked() ?? undefined,
    }),
    (query) => this.productsService.list(query),
  );
  protected readonly count = computed(() => {
    const total = this.products.data()?.totalCount;
    return total === undefined ? '' : `${total} ${total === 1 ? 'produto' : 'produtos'}`;
  });

  protected department(product: Schema['ProductResponse']) {
    return this.departments().get(product.categoryId ?? 0);
  }

  protected blockSaved(): void {
    this.blocking.set(null);
    this.products.reload();
  }
}

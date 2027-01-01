import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ProductsService } from './products.service';
import { FORMATS } from '../../core/format';
import { load } from '../../core/load';
import { Session } from '../../core/session';
import { CategorySelect } from '../../shared/catalog/category-select';
import { flatten } from '../../shared/catalog/category-tree';
import { Lookups } from '../../shared/stores/lookups';
import { UI } from '../../ui';
import { ProductThumb } from '../../ui/product-thumb';

@Component({
  selector: 'app-products',
  imports: [ProductThumb, UI, FORMATS, FormsModule, RouterLink, CategorySelect],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: '.filter { align-items: end; margin-bottom: 20px; }',
  template: `<ui-page-header title="Produtos"
      ><a uiButton routerLink="/backoffice/produtos/novo">Novo produto</a></ui-page-header
    >
    <ui-panel
      ><form class="grid filter" (submit)="$event.preventDefault(); apply()">
        <ui-field label="Buscar"
          ><input
            name="search"
            maxlength="100"
            placeholder="Nome, marca ou código de barras"
            [(ngModel)]="text"
        /></ui-field>
        <ui-field label="Categoria"
          ><app-category-select
            [value]="category()"
            (valueChange)="category.set($event); page.set(1)"
        /></ui-field>
        <div class="go"><button uiButton kind="secondary">Buscar</button></div>
      </form>
      <ui-load [of]="products">
        @if (products.data(); as list) {
          @if (list.items.length) {
            <div class="scroll">
              <table>
                <thead>
                  <tr>
                    <th>Produto</th>
                    <th>Código de barras</th>
                    <th>Categoria</th>
                    <th>Vendido por</th>
                    <th class="num">Preço na loja</th>
                    <th><span class="soft">Ações</span></th>
                  </tr>
                </thead>
                <tbody>
                  @for (p of list.items; track p.id) {
                    <tr>
                      <td class="strong">
                        <span class="item"
                          ><ui-product-thumb [name]="p.name" [image]="p.imageUrl" /><span
                            >{{ p.name }}
                            @if (p.brand) {
                              <div class="soft">{{ p.brand }}</div>
                            }
                          </span></span
                        >
                      </td>
                      <td>{{ p.barcode ?? '–' }}</td>
                      <td>{{ names().get(p.categoryId ?? 0) ?? 'Sem categoria' }}</td>
                      <td>{{ p.type | label }}</td>
                      <td class="num">{{ p.currentPrice?.price | money }}</td>
                      <td class="num">
                        <a
                          uiButton
                          kind="quiet"
                          [routerLink]="['/backoffice/produtos', p.id]"
                          [attr.aria-label]="'Editar ' + p.name"
                          >Editar</a
                        >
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
                search() || category()
                  ? 'Nenhum produto com esse filtro.'
                  : 'Nenhum produto cadastrado.'
              "
            />
          }
        }</ui-load
    ></ui-panel>`,
})
export class Products {
  private readonly productsService = inject(ProductsService);
  private readonly session = inject(Session);
  private readonly tree = inject(Lookups).categories();
  protected readonly size = 20;
  protected readonly text = signal('');
  protected readonly search = signal('');
  protected readonly category = signal<number | null>(null);
  protected readonly page = signal(1);
  protected readonly names = computed(
    () => new Map(flatten(this.tree.data() ?? []).map((c) => [c.id, c.name])),
  );
  protected readonly products = load(
    () => ({
      Page: this.page(),
      PageSize: this.size,
      CompanyId: this.session.companyId(),
      Search: this.search(),
      CategoryId: this.category() ?? undefined,
    }),
    (query) => this.productsService.list(query),
  );
  protected apply(): void {
    this.search.set(this.text().trim());
    this.page.set(1);
  }
}

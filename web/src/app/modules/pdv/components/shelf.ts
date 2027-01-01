import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  linkedSignal,
  output,
  signal,
} from '@angular/core';
import { load } from '../../../core/load';
import { Session } from '../../../core/session';
import { blockFor } from '../../../shared/catalog/blocks';
import { activePackagings } from '../../../shared/catalog/packaging';
import { departmentColor, departmentIndex } from '../../../shared/catalog/departments';
import type { Product } from '../../../shared/catalog/product-search';
import { UI } from '../../../ui';
import { ShelfService } from '../services/shelf.service';
import { ShelfProduct } from './shelf-product';

const STEP = 40;

/** Produtos por departamento, para vender com um toque. */
@Component({
  selector: 'app-shelf',
  imports: [UI, ShelfProduct],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: ` @if (departments.data()?.length) {
      <div class="tabs" role="group" aria-label="Departamentos">
        <button
          type="button"
          [attr.aria-pressed]="department() === null"
          (click)="department.set(null)"
        >
          Todos
        </button>
        @for (d of departments.data(); track d.id) {
          <button
            type="button"
            [attr.aria-pressed]="department() === d.id"
            (click)="department.set(d.id)"
          >
            <i aria-hidden="true" [style.background]="color(d.id)"></i>{{ d.name }}
          </button>
        }
      </div>
    }
    <ui-load [of]="products">
      @if (products.data(); as page) {
        @if (page.items.length) {
          <div class="shelf">
            @for (p of page.items; track p.id) {
              <button
                appShelfProduct
                type="button"
                [product]="p"
                [department]="index().get(p.categoryId ?? 0)"
                [disabled]="!sellable(p) && !isBlocked(p)"
                [blocked]="isBlocked(p)"
                (click)="picked.emit(p)"
              ></button>
            }
          </div>
          @if (size() >= 100 && page.totalCount > page.items.length) {
            <p class="soft rest">
              Mostrando os primeiros {{ page.items.length }} de {{ page.totalCount }}. Use a busca
              para achar os outros.
            </p>
          }
          @if (more()) {
            <button
              uiButton
              kind="secondary"
              type="button"
              class="more"
              (click)="size.set(size() + step)"
            >
              Mostrar mais produtos
            </button>
          }
        } @else {
          <ui-empty
            [text]="
              department()
                ? 'Nenhum produto neste departamento.'
                : 'Cadastre produtos no Catálogo para eles aparecerem aqui.'
            "
          />
        }
      }
    </ui-load>`,
  styles: `
    :host {
      display: block;
    }
    .tabs {
      display: flex;
      flex-wrap: wrap;
      gap: 8px;
      margin-bottom: 16px;
    }
    .tabs button {
      display: inline-flex;
      align-items: center;
      gap: 8px;
      min-height: 44px;
      padding: 0 16px;
      border: 1px solid var(--edge);
      border-radius: 6px;
      background: var(--surface);
      color: var(--ink);
      font: 500 15px var(--sans);
      cursor: pointer;
    }
    .tabs i {
      width: 10px;
      height: 10px;
      border-radius: 2px;
    }
    .tabs button[aria-pressed='true'] {
      border-color: var(--action);
      background: var(--tint);
      color: var(--action);
      font-weight: 600;
    }
    .shelf {
      display: grid;
      grid-template-columns: repeat(auto-fill, minmax(min(100%, 190px), 1fr));
      gap: 12px;
    }
    .rest {
      margin: 20px auto;
      text-align: center;
    }
    .more {
      display: flex;
      margin: 20px auto;
    }
    @media (max-width: 760px) {
      .tabs {
        flex-wrap: nowrap;
        overflow-x: auto;
        padding: 3px;
        margin-bottom: 12px;
      }
      .tabs button {
        flex: none;
      }
      .shelf {
        grid-template-columns: repeat(auto-fill, minmax(150px, 1fr));
        gap: 8px;
      }
    }
  `,
})
export class Shelf {
  readonly picked = output<Product>();
  private readonly shelfService = inject(ShelfService);
  private readonly session = inject(Session);
  protected readonly step = STEP;

  reload(): void {
    this.products.reload();
  }

  /** Com preço da unidade ou de alguma embalagem. */
  protected sellable(product: Product): boolean {
    return !!product.currentPrice || activePackagings(product).some((k) => k.price != null);
  }

  protected isBlocked(product: Product): boolean {
    return blockFor(product, 'Sale', this.session.companyId()) !== undefined;
  }
  protected readonly color = departmentColor;
  protected readonly index = computed(() => departmentIndex(this.departments.data() ?? []));
  protected readonly department = signal<number | null>(null);
  protected readonly size = linkedSignal(() => {
    this.department();
    return STEP;
  });
  protected readonly departments = load(
    () => true,
    () => this.shelfService.categories(),
  );
  /** A API entrega no máximo 100 por página; além disso, a busca é mais rápida que rolar. */
  protected readonly products = load(
    () => ({
      CompanyId: this.session.companyId(),
      CategoryId: this.department() ?? undefined,
      PageSize: Math.min(100, this.size()),
    }),
    (query) => this.shelfService.products(query),
  );
  protected readonly more = computed(
    () => (this.products.data()?.totalCount ?? 0) > this.size() && this.size() < 100,
  );
}

import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  linkedSignal,
  output,
  signal,
} from '@angular/core';
import type { Schema } from '../../../core/api/api';
import { load } from '../../../core/load';
import { Session } from '../../../core/session';
import { blockFor } from '../../../shared/catalog/blocks';
import { UI } from '../../../ui';
import { ShelfService } from '../services/shelf.service';
import { ShelfProduct } from './shelf-product';

const STEP = 40;

/** Prateleira: produtos por departamento, para vender com um toque. */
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
            {{ d.name }}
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
                [disabled]="!p.currentPrice && !isBlocked(p)"
                [blocked]="isBlocked(p)"
                (click)="picked.emit(p)"
              ></button>
            }
          </div>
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
      gap: 8px;
      padding-bottom: 6px;
      overflow-x: auto;
    }
    .tabs button {
      flex: none;
      min-height: 44px;
      padding: 0 18px;
      border: 0;
      border-radius: 4px;
      background: var(--paper);
      color: var(--blue);
      font:
        600 16px Barlow,
        sans-serif;
      cursor: pointer;
    }
    .tabs button:hover {
      background: #e3e6f3;
    }
    .tabs button[aria-pressed='true'] {
      background: var(--blue);
      color: #fff;
    }
    .shelf {
      display: grid;
      grid-template-columns: repeat(auto-fill, minmax(138px, 1fr));
      row-gap: 6px;
    }
    .more {
      margin: 20px auto;
      display: flex;
    }
    ui-empty {
      margin-top: 16px;
      background: var(--paper);
    }
  `,
})
export class Shelf {
  readonly picked = output<Schema['ProductResponse']>();
  private readonly shelfService = inject(ShelfService);
  private readonly session = inject(Session);
  protected readonly step = STEP;

  reload(): void {
    this.products.reload();
  }

  protected isBlocked(product: Schema['ProductResponse']): boolean {
    return blockFor(product, 'Sale', this.session.companyId()) !== undefined;
  }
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

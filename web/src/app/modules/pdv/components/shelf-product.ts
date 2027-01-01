import { ChangeDetectionStrategy, Component, computed, input, linkedSignal } from '@angular/core';
import { activePackagings } from '../../../shared/catalog/packaging';
import { FORMATS } from '../../../core/format';
import { DepartmentTag } from '../../../shared/catalog/department-tag';
import type { Department } from '../../../shared/catalog/departments';
import type { Product } from '../../../shared/catalog/product-search';
import { Icon } from '../../../ui/icon';

/** Um produto para vender com um toque: departamento, nome e preço; a foto só quando existe. */
@Component({
  selector: 'button[appShelfProduct]',
  imports: [FORMATS, DepartmentTag, Icon],
  changeDetection: ChangeDetectionStrategy.OnPush,
  // Continua clicável e focável: ao escolher, o caixa vê o motivo.
  host: { '[attr.aria-disabled]': 'blocked() || null' },
  template: `@if (product().imageUrl && !broken()) {
      <img [src]="product().imageUrl" alt="" loading="lazy" (error)="broken.set(true)" />
    }
    <app-department [department]="department()" />
    <span class="name">{{ product().name }}</span>
    <span class="price">
      @if (blocked()) {
        <span class="blocked"><ui-icon name="lock" />Venda bloqueada</span>
      } @else if (product().currentPrice; as price) {
        {{ price.price | money }}
        @if (product().type !== 'Unit') {
          <small>/{{ product().type === 'Kg' ? 'kg' : 'L' }}</small>
        }
      } @else if (packagings()) {
        <small>Só em embalagem</small>
      } @else {
        <span class="none">Sem preço</span>
      }
    </span>
    @if (packagings(); as names) {
      <span class="packs">Também {{ names }}</span>
    }`,
  styles: `
    :host {
      display: flex;
      flex-direction: column;
      gap: 6px;
      min-height: 124px;
      padding: 14px;
      border: 1px solid var(--line);
      border-radius: 8px;
      background: var(--surface);
      color: var(--ink);
      font: inherit;
      text-align: left;
      cursor: pointer;
    }
    :host(:hover:enabled) {
      border-color: var(--action);
    }
    :host(:disabled),
    :host([aria-disabled='true']) {
      background: var(--neutral);
      color: var(--soft);
      cursor: not-allowed;
    }
    img {
      width: 100%;
      height: 88px;
      object-fit: contain;
      background: #fff;
    }
    app-department {
      font-size: 13px;
      color: var(--soft);
    }
    .name {
      display: -webkit-box;
      overflow: hidden;
      font-size: 17px;
      font-weight: 500;
      line-height: 1.25;
      -webkit-box-orient: vertical;
      -webkit-line-clamp: 2;
    }
    .price {
      margin-top: auto;
      font-size: 20px;
      font-weight: 600;
    }
    small {
      font-size: 14px;
      font-weight: 500;
    }
    .packs {
      color: var(--soft);
      font-size: 13px;
    }
    .blocked,
    .none {
      display: inline-flex;
      align-items: center;
      gap: 6px;
      font-size: 14px;
    }
    .blocked {
      color: var(--red);
    }
    .blocked ui-icon {
      font-size: 11px;
    }
  `,
})
export class ShelfProduct {
  readonly product = input.required<Product>();
  readonly blocked = input(false);
  readonly department = input<Department>();
  protected readonly packagings = computed(() =>
    // Sem preço nenhum, não há o que oferecer.
    activePackagings(this.product())
      .filter((k) => k.price != null)
      .map((k) => k.name)
      .join(', '),
  );
  protected readonly broken = linkedSignal(() => {
    this.product();
    return false;
  });
}

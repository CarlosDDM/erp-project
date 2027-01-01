import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  inject,
  input,
  output,
  signal,
  viewChild,
} from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { Schema } from '../../core/api/api';
import { ProductLookupService } from './product-lookup.service';
import { FORMATS } from '../../core/format';
import { messageOf } from '../../core/load';
import { Toasts } from '../../core/toasts';
import { Icon } from '../../ui/icon';
import type { Packaging } from './packaging';

/** O que as telas compartilhadas leem de um produto: a resposta do PDV é enxuta e traz só isto. */
export type Product = Pick<
  Schema['ProductResponse'],
  'id' | 'name' | 'brand' | 'barcode' | 'type' | 'imageUrl' | 'blocks' | 'categoryId'
> & {
  currentPrice?: { price: number } | null;
  saleMultiple?: number | null;
  packagings?: Packaging[] | null;
  scannedPackagingId?: number | null;
};
export interface PickedProduct {
  product: Product;
  /** Veio de um código de barras, que já diz se é a unidade ou a embalagem. */
  scanned?: boolean;
  /** Informada como "3*código"; nula quando não foi digitada. */ quantity: number | null;
}

/** Separa "3*7891234567890" em quantidade e termo. */
export function parseEntry(text: string): { quantity: number | null; term: string } {
  const match = /^\s*(\d+(?:[.,]\d{1,3})?)\s*\*\s*(.*)$/.exec(text);
  return match
    ? { quantity: Number(match[1].replace(',', '.')), term: match[2].trim() }
    : { quantity: null, term: text.trim() };
}

/** Busca por nome ou marca, ou lê o código de barras. Setas e Enter escolhem sem usar o mouse. */
@Component({
  selector: 'app-product-search',
  imports: [FORMATS, Icon],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: ` <input
      #box
      type="text"
      role="combobox"
      autocomplete="off"
      aria-controls="resultados"
      [attr.aria-expanded]="open()"
      [attr.aria-label]="label()"
      [placeholder]="placeholder()"
      [value]="text()"
      (input)="type(box.value)"
      (keydown)="key($event)"
      (blur)="close()"
    />
    @if (open()) {
      <ul id="resultados" role="listbox">
        @for (p of results(); track p.id; let i = $index) {
          <li
            role="option"
            [attr.aria-selected]="i === active()"
            (mousedown)="$event.preventDefault(); pick(p)"
          >
            <span
              >{{ p.name }}
              @if (p.brand) {
                <small>{{ p.brand }}</small>
              }
            </span>
            @if (note()(p); as text) {
              <span class="blocked"><ui-icon name="lock" />{{ text }}</span>
            } @else if (showPrice()) {
              <b>{{ p.currentPrice ? (p.currentPrice.price | money) : 'sem preço' }}</b>
            }
          </li>
        } @empty {
          <li class="none">Nenhum produto encontrado para “{{ text() }}”.</li>
        }
        @if (total() > results().length) {
          <li class="none">
            Mostrando {{ results().length }} de {{ total() }}. Digite mais para achar os outros.
          </li>
        }
      </ul>
    }`,
  styles: `
    :host {
      position: relative;
      display: block;
    }
    ul {
      position: absolute;
      z-index: 5;
      inset: calc(100% + 4px) 0 auto;
      max-height: 340px;
      margin: 0;
      padding: 0;
      overflow: auto;
      list-style: none;
      background: var(--surface);
      border: 1px solid var(--edge);
      border-radius: 8px;
      box-shadow: 0 8px 24px rgb(27 33 48 / 0.16);
      color: var(--ink);
      font-size: 15px;
    }
    li {
      display: flex;
      justify-content: space-between;
      gap: 16px;
      padding: 12px 14px;
      cursor: pointer;
    }
    li[aria-selected='true'],
    li:not(.none):hover {
      background: var(--tint);
    }
    .blocked {
      display: inline-flex;
      align-items: center;
      gap: 6px;
      color: var(--red);
      font-size: 14px;
      font-weight: 600;
      white-space: nowrap;
    }
    small {
      color: var(--soft);
      font-size: 14px;
    }
    .none {
      cursor: default;
      color: var(--soft);
    }
  `,
})
export class ProductSearch {
  readonly companyId = input<number>();
  readonly label = input('Buscar produto');
  readonly placeholder = input('Nome, marca ou código de barras');
  readonly showPrice = input(true);
  /** Aviso de um resultado, como "Venda bloqueada"; aparece no lugar do preço. */
  readonly note = input<(product: Product) => string | null>(() => null);
  readonly picked = output<PickedProduct>();

  private readonly productLookupService = inject(ProductLookupService);
  private readonly toasts = inject(Toasts);
  private readonly box = viewChild.required<ElementRef<HTMLInputElement>>('box');
  private timer?: ReturnType<typeof setTimeout>;
  private searched = '';
  private scans: Promise<void> = Promise.resolve();

  protected readonly text = signal('');
  protected readonly results = signal<Product[]>([]);
  protected readonly total = signal(0);
  protected readonly open = signal(false);
  protected readonly active = signal(0);

  focus(): void {
    this.box().nativeElement.focus();
  }

  protected type(value: string): void {
    this.text.set(value);
    clearTimeout(this.timer);
    const { term } = parseEntry(value);

    if (term.length < 2 || isBarcode(term)) this.close();
    else this.timer = setTimeout(() => void this.search(term), 250);
  }

  protected key(event: KeyboardEvent): void {
    if (event.key === 'ArrowDown' || event.key === 'ArrowUp') {
      event.preventDefault();
      const count = this.results().length;
      if (count)
        this.active.update((i) => (i + (event.key === 'ArrowDown' ? 1 : count - 1)) % count);
    } else if (event.key === 'Escape' && this.open()) {
      event.stopPropagation();
      event.preventDefault();
      this.close();
    } else if (event.key === 'Enter') {
      event.preventDefault();
      void this.confirm();
    }
  }

  protected pick(product: Product): void {
    const { quantity } = parseEntry(this.text());
    this.clear();
    this.picked.emit({ product, quantity });
  }

  protected close(): void {
    this.open.set(false);
    this.active.set(0);
  }

  private async confirm(): Promise<void> {
    const { term, quantity } = parseEntry(this.text());
    clearTimeout(this.timer);
    if (!term) return;

    if (isBarcode(term)) {
      // O campo esvazia na hora e as leituras entram em fila: o leitor não espera a resposta.
      this.clear();
      this.scans = this.scans.then(() => this.scan(term, quantity));
      return;
    }

    if (this.searched !== term || !this.open()) {
      await this.search(term);
      if (this.results().length !== 1) return;
    }

    const chosen = this.results()[this.active()];
    if (chosen) this.pick(chosen);
  }

  private async scan(barcode: string, quantity: number | null): Promise<void> {
    try {
      const product = await firstValueFrom(
        this.productLookupService.byBarcode(barcode, { companyId: this.companyId() }),
      );
      this.picked.emit({ product, quantity, scanned: true });
    } catch (error) {
      this.toasts.error(`${barcode}: ${messageOf(error)}`);
    }
  }

  private async search(term: string): Promise<void> {
    try {
      const page = await firstValueFrom(
        this.productLookupService.search({
          Search: term,
          CompanyId: this.companyId(),
          PageSize: 12,
        }),
      );
      // Resposta atrasada de um termo que já mudou.
      if (parseEntry(this.text()).term !== term) return;
      this.searched = term;
      this.results.set(page.items);
      this.total.set(page.totalCount);
      this.active.set(0);
      this.open.set(true);
    } catch (error) {
      this.toasts.error(messageOf(error));
    }
  }

  private clear(): void {
    this.text.set('');
    this.box().nativeElement.value = '';
    this.close();
  }
}

const isBarcode = (term: string): boolean => /^\d{8,20}$/.test(term);

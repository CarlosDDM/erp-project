import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  inject,
  input,
  linkedSignal,
  model,
  signal,
} from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { Schema } from '../../../core/api/api';
import { messageOf } from '@erp/comum/core/load';
import { Toasts } from '@erp/comum/core/toasts';
import { SuppliersService } from './suppliers.service';

type Supplier = Schema['SupplierResponse'];

const SHOWN = 12;

/**
 * Escolha de fornecedor digitando o nome ou o CNPJ: a lista cresce demais para um `select`.
 * Vazio significa nenhum escolhido.
 */
@Component({
  selector: 'app-supplier-search',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<input
      type="text"
      role="combobox"
      autocomplete="off"
      aria-label="Fornecedor"
      aria-controls="fornecedores"
      [attr.aria-expanded]="open()"
      [placeholder]="placeholder()"
      [value]="text()"
      (focus)="search()"
      (input)="type($any($event.target).value)"
      (keydown)="key($event)"
      (blur)="open.set(false)"
    />
    @if (open()) {
      <ul id="fornecedores" role="listbox">
        @for (s of results(); track s.id; let i = $index) {
          <li
            role="option"
            [attr.aria-selected]="i === active()"
            (mousedown)="$event.preventDefault(); pick(s)"
          >
            {{ s.name }}
          </li>
        } @empty {
          <li class="none">Nenhum fornecedor encontrado.</li>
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
    }
    li {
      padding: 12px 14px;
      cursor: pointer;
    }
    li[aria-selected='true'],
    li:not(.none):hover {
      background: var(--tint);
    }
    .none {
      cursor: default;
      color: var(--soft);
    }
  `,
})
export class SupplierSearch {
  readonly value = model<number | null>(null);
  readonly placeholder = input('Nome ou CNPJ');
  /** O nome de quem já vem escolhido, como em uma nota salva. */
  readonly initial = input('');

  private readonly suppliersService = inject(SuppliersService);
  private readonly toasts = inject(Toasts);
  private timer?: ReturnType<typeof setTimeout>;
  private latest = 0;

  protected readonly text = linkedSignal(() => this.initial());
  protected readonly results = signal<Supplier[]>([]);
  protected readonly total = signal(0);
  protected readonly active = signal(0);
  protected readonly open = signal(false);

  constructor() {
    inject(DestroyRef).onDestroy(() => clearTimeout(this.timer));
  }

  protected type(value: string): void {
    this.text.set(value);
    // O que está escrito não é mais o escolhido.
    this.value.set(null);
    clearTimeout(this.timer);
    this.timer = setTimeout(() => void this.search(), 250);
  }

  protected async search(): Promise<void> {
    const request = ++this.latest;
    // Com um fornecedor escolhido, o campo mostra o nome dele: a lista volta a ser a inteira.
    const term = this.value() === null ? this.text().trim() : '';

    try {
      const page = await firstValueFrom(
        this.suppliersService.list({ Search: term, PageSize: SHOWN }),
      );
      // Resposta atrasada de um termo que já mudou.
      if (request !== this.latest) return;
      this.results.set(page.items);
      this.total.set(page.totalCount);
      this.active.set(0);
      this.open.set(true);
    } catch (error) {
      this.toasts.error(messageOf(error));
    }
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
      this.open.set(false);
    } else if (event.key === 'Enter') {
      // Enter escolhe o fornecedor, e não envia o formulário.
      event.preventDefault();
      const chosen = this.results()[this.active()];
      if (this.open() && chosen) this.pick(chosen);
    }
  }

  protected pick(supplier: Supplier): void {
    this.latest++;
    this.value.set(supplier.id);
    this.text.set(supplier.name);
    this.open.set(false);
  }
}

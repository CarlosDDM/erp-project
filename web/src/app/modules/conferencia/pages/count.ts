import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  ElementRef,
  computed,
  effect,
  inject,
  input,
  linkedSignal,
  signal,
  viewChild,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { ApiError, Schema } from '../../../core/api/api';
import { FORMATS } from '../../../core/format';
import { load, messageOf } from '../../../core/load';
import { Session } from '../../../core/session';
import { Toasts } from '../../../core/toasts';
import { uuid } from '../../../core/uuid';
import { parseEntry } from '../../../shared/catalog/product-search';
import { UI } from '../../../ui';
import { Confirm } from '../../../ui/confirm';
import { CountingService } from '../services/counting.service';
import { Read, ReadQueue } from '../services/read-queue.store';
import { beep } from './beep';

type Item = Schema['CountedItemResponse'];
type Product = Schema['CountingProductResponse'];
type Extra = Omit<Read, 'id' | 'round' | 'userId' | 'damaged'> & { damaged?: number };

/** A janela aberta: o que se está digitando. */
type Asking =
  | { kind: 'total' | 'damaged' | 'note' | 'weight'; item: Item }
  | { kind: 'product'; product: Product };

const keyOf = (item: Pick<Item, 'productId' | 'code'>): string =>
  item.productId === null ? `c${item.code}` : `p${item.productId}`;

/**
 * A contagem de uma nota, feita para uma mão, em pé, com leitor ou coletor que funciona como teclado: o campo de
 * leitura recupera o foco sozinho, sem abrir o teclado do aparelho. Não mostra nada do que a nota espera.
 */
@Component({
  selector: 'app-counting',
  imports: [UI, FORMATS, FormsModule, RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './count.html',
  styleUrl: './count.css',
  host: { '(document:keydown)': 'typing($event)' },
})
export class Count {
  readonly id = input.required<string>();

  private readonly countingService = inject(CountingService);
  private readonly session = inject(Session);
  private readonly toasts = inject(Toasts);
  private readonly confirm = inject(Confirm);
  private readonly router = inject(Router);
  protected readonly queue = inject(ReadQueue);
  private readonly field = viewChild<ElementRef<HTMLInputElement>>('field');

  private readonly noteId = computed(() => Number(this.id()));
  protected readonly note = load(
    () => this.noteId(),
    (id) => this.countingService.note(id),
  );
  /** O que o servidor disse por último, atualizado a cada leitura respondida. */
  protected readonly items = linkedSignal<Item[]>(() => this.note.data()?.items ?? []);
  private readonly currentKey = signal<string | null>(null);
  protected readonly current = computed(
    () => this.items().find((i) => keyOf(i) === this.currentKey()) ?? this.items()[0] ?? null,
  );

  /** O termo da busca por nome que está na tela. */
  protected readonly searched = signal('');
  /** Teclado na tela só quando a pessoa pede. */
  protected readonly keyboard = signal(false);
  protected readonly results = signal<Product[] | null>(null);
  protected readonly asking = signal<Asking | null>(null);
  protected readonly value = signal<number | null>(null);
  protected readonly packagingUnits = signal(1);
  protected readonly remark = signal('');
  protected readonly finishing = signal(false);
  /** A contagem já terminou, por esta pessoa ou por outra. */
  protected readonly closed = signal<string | null>(null);

  protected readonly pending = computed(() =>
    this.queue.pending().filter((q) => q.noteId === this.noteId()),
  );
  protected readonly rejected = computed(() =>
    this.queue.rejected().filter((r) => r.noteId === this.noteId()),
  );
  protected readonly keyOf = keyOf;

  /** Quantas respostas de leitura chegaram, para uma releitura antiga não passar por cima. */
  private answered = 0;

  constructor() {
    this.queue.answers.pipe(takeUntilDestroyed()).subscribe(({ noteId, answer }) => {
      if (noteId !== this.noteId()) return;
      this.answered++;
      if (answer.needsWeight) {
        this.ask({ kind: 'weight', item: answer.item });
        return;
      }
      // Código que o cadastro não tem: o som chama quem está olhando para a mercadoria.
      if (answer.item.productId === null && answer.item.lastUnits > 0) beep();
      this.put(answer.item);
    });
    this.queue.refusals.pipe(takeUntilDestroyed()).subscribe((refused) => {
      if (refused.noteId !== this.noteId()) return;
      beep();
      // Finalizada ou devolvida para contagem: reler diz qual.
      void this.refresh();
    });

    // O campo já abre pronto para o leitor.
    effect(() => this.focus());

    // O que outra pessoa contou aparece sozinho.
    const timer = setInterval(() => void this.refresh(), 8_000);
    inject(DestroyRef).onDestroy(() => clearInterval(timer));
  }

  /** Depois de um toque fora, o leitor continua escrevendo no campo. */
  protected refocus(): void {
    setTimeout(() => {
      const active = document.activeElement;
      if (!this.asking() && (!active || active === document.body)) this.focus();
    }, 60);
  }

  protected focus(): void {
    this.field()?.nativeElement.focus({ preventScroll: true });
  }

  /** O leitor digitando com o foco em um botão: a primeira tecla já vai para o campo. */
  protected typing(event: KeyboardEvent): void {
    const target = event.target as HTMLElement;
    if (this.asking() || event.ctrlKey || event.altKey || event.metaKey) return;
    if (event.key.length !== 1 || event.key === ' ') return;
    if (target.closest('input, textarea, select, dialog')) return;
    this.focus();
  }

  protected toggleKeyboard(): void {
    this.keyboard.update((k) => !k);
    const field = this.field()!.nativeElement;
    // O aparelho só relê o modo do teclado quando o campo ganha o foco de novo.
    field.inputMode = this.keyboard() ? 'text' : 'none';
    field.blur();
    this.focus();
  }

  protected enter(event: Event): void {
    event.preventDefault();
    const field = event.target as HTMLInputElement;
    const { term, quantity } = parseEntry(field.value);
    // O campo esvazia na hora: o leitor não espera a resposta.
    field.value = '';
    if (!term) return;

    // Um código não tem espaço e traz vários números; o resto é nome.
    if (/^\S*\d{6}\S*$/.test(term)) {
      this.results.set(null);
      this.send({ code: term.slice(0, 30), quantity }, term);
    } else void this.search(term);
  }

  private async search(term: string): Promise<void> {
    try {
      this.results.set(await firstValueFrom(this.countingService.products(term)));
      this.searched.set(term);
    } catch (error) {
      this.toasts.error(messageOf(error));
    }
  }

  protected pick(product: Product): void {
    this.results.set(null);
    this.value.set(product.type === 'Unit' ? 1 : null);
    this.packagingUnits.set(1);
    this.asking.set({ kind: 'product', product });
  }

  /** Nome ou código que o cadastro não tem: anota assim mesmo. */
  protected unidentified(text: string): void {
    this.results.set(null);
    this.send({ code: text.slice(0, 30), quantity: 1 }, text);
    this.focus();
  }

  protected step(item: Item, quantity: number): void {
    this.currentKey.set(keyOf(item));
    this.send({ ...this.target(item), quantity }, item.name);
    this.focus();
  }

  protected select(item: Item): void {
    this.currentKey.set(keyOf(item));
    this.focus();
  }

  protected ask(asking: Exclude<Asking, { kind: 'product' }>): void {
    const { kind, item } = asking;
    this.value.set(kind === 'total' ? item.counted : kind === 'damaged' ? item.damaged : null);
    this.remark.set(item.note ?? '');
    this.asking.set(asking);
  }

  protected closeAsking(): void {
    this.asking.set(null);
    setTimeout(() => this.focus(), 60);
  }

  protected confirmAsking(): void {
    const asking = this.asking()!;
    const value = this.value();

    if (asking.kind === 'note') {
      this.send({ ...this.target(asking.item), note: this.remark().trim() }, asking.item.name);
    } else if (value === null || value < 0) {
      return;
    } else if (asking.kind === 'product') {
      if (!value) return;
      this.send(
        { productId: asking.product.id, quantity: value * this.packagingUnits() },
        asking.product.name,
      );
    } else if (asking.kind === 'weight') {
      if (value) this.send({ ...this.target(asking.item), quantity: value }, asking.item.name);
    } else if (asking.kind === 'total') {
      const item = asking.item;
      if (value !== item.counted)
        this.send(
          { ...this.target(item), quantity: value - item.counted, expectedTotal: item.counted },
          item.name,
        );
    } else {
      const item = asking.item;
      if (value !== item.damaged)
        this.send(
          { ...this.target(item), damaged: value - item.damaged, expectedDamaged: item.damaged },
          item.name,
        );
    }

    this.closeAsking();
  }

  protected async finish(): Promise<void> {
    const count = this.items().filter((i) => i.counted > 0).length;
    const ok = await this.confirm.ask({
      title: 'Finalizar a contagem?',
      text: `${count} ${count === 1 ? 'produto contado' : 'produtos contados'}. Depois de finalizar não dá para mudar.`,
      action: 'Finalizar contagem',
    });
    if (!ok || this.pending().length) return;

    this.finishing.set(true);
    try {
      // Enviar de novo é seguro: uma contagem já finalizada responde que deu certo.
      await this.countingService.finish(this.noteId(), {
        round: this.note.data()!.round,
        userId: this.session.current.userId,
      });
      this.queue.dismiss(this.noteId());
      this.toasts.ok('Contagem finalizada.');
      void this.router.navigateByUrl('/');
    } catch (error) {
      this.toasts.error(
        error instanceof ApiError && (error.status === 0 || error.status >= 500)
          ? 'Sem resposta do servidor. Toque em Finalizar contagem de novo.'
          : messageOf(error),
      );
      void this.refresh();
    } finally {
      this.finishing.set(false);
    }
  }

  protected dismiss(): void {
    this.queue.dismiss(this.noteId());
    this.focus();
  }

  protected readText(item: Item): string {
    if (!item.lastUnits) return '';
    const amount = (value: number) => value.toLocaleString('pt-BR', { maximumFractionDigits: 3 });
    if (item.lastUnits < 0) return `Retirado agora: ${amount(-item.lastUnits)}`;
    if (item.lastPackagingName) {
      const packages = item.lastUnits / item.lastPackageUnits;
      const name = item.lastPackagingName.toLocaleLowerCase('pt-BR').split(' ')[0];
      return `Lido agora: ${amount(packages)} ${name} com ${item.lastPackageUnits}`;
    }
    return `Lido agora: ${amount(item.lastUnits)}`;
  }

  protected unitOf(item: Item): string {
    if (item.type === 'Kg') return 'quilos contados';
    if (item.type === 'Lt') return 'litros contados';
    return item.counted === 1 ? 'unidade contada' : 'unidades contadas';
  }

  private target(item: Item): Extra {
    return item.productId === null ? { code: item.code } : { productId: item.productId };
  }

  private send(extra: Extra, label: string): void {
    const note = this.note.data();
    if (!note || this.closed()) return;
    this.queue.add({
      noteId: this.noteId(),
      label,
      body: {
        damaged: 0,
        ...extra,
        id: uuid(),
        round: note.round,
        userId: this.session.current.userId,
      },
    });
  }

  private put(item: Item): void {
    const key = keyOf(item);
    const others = this.items().filter((i) => keyOf(i) !== key);
    const visible = item.counted > 0 || item.note !== null;
    this.items.set(visible ? [item, ...others] : others);
    if (visible) this.currentKey.set(key);
  }

  /** Relê a contagem, sem passar por cima de uma resposta que chegue durante a consulta. */
  private async refresh(): Promise<void> {
    if (this.closed() || this.pending().length) return;
    const before = this.answered;

    try {
      const note = await firstValueFrom(this.countingService.note(this.noteId()));
      if (before !== this.answered || this.pending().length) return;
      if (note.round !== this.note.data()?.round) this.note.reload();
      else this.items.set(note.items);
    } catch (error) {
      if (error instanceof ApiError && (error.status === 409 || error.status === 404))
        this.closed.set(error.message);
    }
  }
}

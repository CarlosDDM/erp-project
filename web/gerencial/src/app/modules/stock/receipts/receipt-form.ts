import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
  linkedSignal,
  output,
  signal,
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { of } from 'rxjs';
import type { Schema } from '../../../core/api/api';
import { toInputDate } from '@erp/comum/core/dates';
import { FORMATS } from '@erp/comum/core/format';
import { load, messageOf } from '@erp/comum/core/load';
import { Session } from '@erp/comum/core/session';
import { Toasts } from '@erp/comum/core/toasts';
import { uuid } from '@erp/comum/core/uuid';
import { blockFor, blockMessage } from '@erp/comum/catalog/blocks';
import { activePackagings, scannedPackaging } from '@erp/comum/catalog/packaging';
import { PickedProduct, Product, ProductSearch } from '@erp/comum/catalog/product-search';
import { CompanySelect } from '../../../shared/stores/company-select';
import { Lookups } from '../../../shared/stores/lookups';
import { UI } from '@erp/comum/ui';
import { Confirm } from '@erp/comum/ui/confirm';
import { noteTotals } from './receipt-cost';
import { ReceiptSteps } from './receipt-steps';
import { moment, receiptTitle } from './receipt-title';
import { ReceiptsService } from './receipts.service';
import { SupplierSearch } from '../suppliers/supplier-search';

type Receipt = Schema['ReceiptResponse'];

interface Line {
  key: number;
  productId: number;
  name: string;
  kg: boolean;
  packagingId: number | null;
  packagingName: string | null;
  packageUnits: number;
  quantity: number | null;
  unitPrice: number | null;
  note: string | null;
}

interface Form {
  supplierId: number | null;
  number: string;
  series: string;
  issuedOn: string;
  arrivedOn: string;
  note: string;
  freight: number | null;
  discount: number | null;
  addedTaxes: number | null;
  recoverableTaxes: number | null;
  lines: Line[];
}

let nextKey = 1;

const formOf = (r: Receipt | null): Form => ({
  supplierId: r?.supplierId ?? null,
  number: r?.number ?? '',
  series: r?.series ?? '',
  issuedOn: r?.issuedOn ?? '',
  arrivedOn: r ? (r.arrivedOn ?? '') : toInputDate(new Date()),
  note: r?.note ?? '',
  freight: r?.freight || null,
  discount: r?.discount || null,
  addedTaxes: r?.addedTaxes || null,
  recoverableTaxes: r?.recoverableTaxes || null,
  lines: (r?.items ?? []).map((i) => ({
    key: nextKey++,
    productId: i.productId,
    name: i.productName,
    kg: i.productType !== 'Unit',
    packagingId: i.packagingId,
    packagingName: i.packagingName,
    packageUnits: i.packageUnits,
    quantity: i.quantity,
    unitPrice: i.unitPrice,
    note: i.note,
  })),
});

const content = (f: Form): string =>
  JSON.stringify({ ...f, lines: f.lines.map(({ key: _, ...line }) => line) });

/** Lançar a nota: cabeçalho, itens e os valores da nota inteira. */
@Component({
  selector: 'app-receipt-form',
  imports: [
    UI,
    FORMATS,
    FormsModule,
    RouterLink,
    ProductSearch,
    SupplierSearch,
    CompanySelect,
    ReceiptSteps,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './receipt-form.html',
  styleUrl: './receipt-form.css',
})
export class ReceiptForm {
  readonly receipt = input.required<Receipt | null>();
  readonly changed = output<Receipt>();

  private readonly receiptsService = inject(ReceiptsService);
  private readonly session = inject(Session);
  private readonly toasts = inject(Toasts);
  private readonly confirm = inject(Confirm);
  protected readonly companies = inject(Lookups).companies();
  /** O mesmo em todas as tentativas desta tela: repetir depois de uma falha não cria outra nota. */
  private readonly clientId = uuid();

  protected readonly busy = signal(false);
  protected readonly form = linkedSignal(() => formOf(this.receipt()));
  protected readonly company = linkedSignal<number>(
    () => this.receipt()?.companyId ?? this.session.current.companyId,
  );
  /** O item cuja observação está sendo escrita. */
  protected readonly noting = signal<Line | null>(null);

  protected readonly title = computed(() => {
    const r = this.receipt();
    return r ? receiptTitle(r.number) : 'Nova entrada';
  });
  protected readonly subtitle = computed(() => {
    const r = this.receipt();
    return r ? `Rascunho, lançado por ${r.createdBy} ${moment(r.createdAt)}` : undefined;
  });

  private readonly options = load(
    () => (this.receipt() ? undefined : this.company()),
    (companyId) => this.receiptsService.options(companyId),
  );
  protected readonly checkGoods = computed(
    () => this.receipt()?.checkGoods ?? this.options.data()?.effective.checkGoods ?? true,
  );

  /** Cadastro dos produtos da nota, para as embalagens e os bloqueios. */
  private readonly picked = signal(new Map<number, Product>());
  private readonly loaded = load(
    () => {
      const ids = [...new Set((this.receipt()?.items ?? []).map((i) => i.productId))];
      return ids.length ? ids : undefined;
    },
    (ids) => (ids.length ? this.receiptsService.products(ids) : of([])),
  );
  private readonly catalog = computed(() => {
    const map = new Map<number, Product>((this.loaded.data() ?? []).map((p) => [p.id, p]));
    for (const [id, product] of this.picked()) map.set(id, product);
    return map;
  });

  protected readonly totals = computed(() => noteTotals(this.form().lines, this.form()));
  protected readonly warnings = computed(() => {
    const company = this.company();
    const seen = new Set<number>();
    return this.form().lines.flatMap((line) => {
      const product = this.catalog().get(line.productId);
      const block = product && blockFor(product, 'StockEntry', company);
      if (!block || seen.has(line.productId)) return [];
      seen.add(line.productId);
      return [blockMessage(product, block)];
    });
  });
  protected readonly complete = computed(() => {
    const f = this.form();
    return (
      f.supplierId !== null &&
      f.lines.every((l) => (l.quantity ?? 0) > 0 && (l.unitPrice ?? 0) > 0) &&
      (f.discount ?? 0) <= this.totals().products
    );
  });
  protected readonly ready = computed(() => this.complete() && this.form().lines.length > 0);

  protected readonly entryNote = computed(() => {
    const company = this.company();
    return (product: Product) =>
      blockFor(product, 'StockEntry', company) ? 'Entrada bloqueada' : null;
  });

  protected packagings(line: Line) {
    const product = this.catalog().get(line.productId);
    const list = product ? activePackagings(product) : [];
    // A embalagem já gravada continua na lista mesmo desativada depois.
    return line.packagingId && !list.some((p) => p.id === line.packagingId)
      ? [...list, { id: line.packagingId, name: line.packagingName!, units: line.packageUnits }]
      : list;
  }

  protected set<K extends keyof Form>(key: K, value: Form[K]): void {
    this.form.update((f) => ({ ...f, [key]: value }));
  }

  protected edit(line: Line, change: Partial<Line>): void {
    this.form.update((f) => ({
      ...f,
      lines: f.lines.map((l) => (l.key === line.key ? { ...l, ...change } : l)),
    }));
  }

  protected pack(line: Line, packagingId: number | null): void {
    const packaging = this.packagings(line).find((p) => p.id === packagingId);
    this.edit(line, {
      packagingId: packaging?.id ?? null,
      packagingName: packaging?.name ?? null,
      packageUnits: packaging?.units ?? 1,
    });
  }

  protected add({ product, quantity, scanned }: PickedProduct): void {
    this.picked.update((map) => new Map(map).set(product.id, product));
    const packaging = scannedPackaging(product);
    const same = this.form().lines.find(
      (l) => l.productId === product.id && l.packagingId === (packaging?.id ?? null),
    );

    // Passar o leitor de novo soma na linha; escolher pelo nome abre outra, que a nota pode repetir.
    if (same && scanned) {
      this.edit(same, { quantity: (same.quantity ?? 0) + (quantity ?? 1) });
      return;
    }

    this.set('lines', [
      ...this.form().lines,
      {
        key: nextKey++,
        productId: product.id,
        name: product.name,
        kg: product.type !== 'Unit',
        packagingId: packaging?.id ?? null,
        packagingName: packaging?.name ?? null,
        packageUnits: packaging?.units ?? 1,
        quantity: quantity ?? 1,
        unitPrice: null,
        note: null,
      },
    ]);
  }

  protected remove(line: Line): void {
    this.set(
      'lines',
      this.form().lines.filter((l) => l.key !== line.key),
    );
  }

  protected saveNote(text: string): void {
    this.edit(this.noting()!, { note: text.trim() || null });
    this.noting.set(null);
  }

  protected async draft(): Promise<void> {
    await this.run(async () => {
      const saved = await this.save();
      this.toasts.ok('Rascunho salvo.');
      return saved;
    });
  }

  protected async send(): Promise<void> {
    await this.run(async () => {
      const saved = await this.save();
      const sent = await this.receiptsService.send(saved.id, {
        userId: this.session.current.userId,
        version: saved.version,
      });
      this.toasts.ok('Nota mandada para conferência.');
      return sent;
    });
  }

  protected async finish(): Promise<void> {
    const ok = await this.confirm.ask({
      title: 'Concluir a entrada?',
      text: 'A mercadoria entra no estoque e o custo muda agora, sem conferência.',
      action: 'Concluir entrada',
    });
    if (!ok) return;

    await this.run(async () => {
      const saved = await this.save();
      const done = await this.receiptsService.complete(saved.id, {
        userId: this.session.current.userId,
        version: saved.version,
      });
      this.toasts.ok('Entrada concluída.');
      return done;
    });
  }

  protected async cancel(): Promise<void> {
    const reason = await this.confirm.ask({
      title: 'Cancelar a nota?',
      text: 'Ela fica no histórico como cancelada e o número volta a poder ser lançado.',
      reason: 'Motivo',
      action: 'Cancelar nota',
      danger: true,
    });
    if (!reason) return;

    await this.run(async () => {
      const canceled = await this.receiptsService.cancel(this.receipt()!.id, {
        userId: this.session.current.userId,
        reason,
      });
      this.toasts.ok('Nota cancelada.');
      return canceled;
    });
  }

  /** Grava só o que mudou: salvar à toa encheria o histórico. */
  private async save(): Promise<Receipt> {
    const receipt = this.receipt();
    const f = this.form();

    if (receipt && content(f) === content(formOf(receipt))) return receipt;

    const body = {
      clientId: this.clientId,
      companyId: this.company(),
      supplierId: f.supplierId!,
      userId: this.session.current.userId,
      number: f.number.trim() || null,
      series: f.series.trim() || null,
      issuedOn: f.issuedOn || null,
      arrivedOn: f.arrivedOn || null,
      note: f.note.trim() || null,
      freight: f.freight ?? 0,
      discount: f.discount ?? 0,
      addedTaxes: f.addedTaxes ?? 0,
      recoverableTaxes: f.recoverableTaxes ?? 0,
      items: f.lines.map((l) => ({
        productId: l.productId,
        quantity: l.quantity!,
        unitPrice: l.unitPrice!,
        packagingId: l.packagingId,
        note: l.note,
      })),
      version: receipt?.version ?? null,
    };

    return receipt
      ? this.receiptsService.update(receipt.id, body)
      : this.receiptsService.create(body);
  }

  private async run(action: () => Promise<Receipt>): Promise<void> {
    if (this.busy()) return;
    this.busy.set(true);

    try {
      this.changed.emit(await action());
    } catch (error) {
      this.toasts.error(messageOf(error));
    } finally {
      this.busy.set(false);
    }
  }
}

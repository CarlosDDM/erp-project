import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { FORMATS } from '../../core/format';
import type { Product } from '../../shared/catalog/product-search';
import { UI } from '../../ui';

export interface PurchaseItem {
  product: Product;
  quantity: number | null;
  unitPrice: number | null;
  discount: number | null;
  freight: number | null;
  addedTaxes: number | null;
  recoverableTaxes: number | null;
  /** Quando o código lido foi o de uma caixa. */
  note?: string | null;
}

const costs = [
  { key: 'unitPrice', label: 'Preço unitário' },
  { key: 'discount', label: 'Desconto' },
  { key: 'freight', label: 'Frete' },
  { key: 'addedTaxes', label: 'Impostos somados' },
  { key: 'recoverableTaxes', label: 'Impostos recuperáveis' },
] as const;

/** Custo da linha, com a mesma conta da API. */
export function lineCost(l: Omit<PurchaseItem, 'product'>): { real: number; net: number } {
  const real =
    Math.round((l.quantity ?? 0) * (l.unitPrice ?? 0) * 100) / 100 -
    (l.discount ?? 0) +
    (l.freight ?? 0) +
    (l.addedTaxes ?? 0);
  return { real, net: real - (l.recoverableTaxes ?? 0) };
}

@Component({
  selector: 'app-purchase-line',
  imports: [UI, FORMATS],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<fieldset>
    <legend>{{ item().product.name }}</legend>
    @if (item().note; as note) {
      <p class="soft">{{ note }}</p>
    }
    @if (warning()) {
      <p class="bad strong" role="alert">{{ warning() }}</p>
    }
    <div class="line">
      <ui-field label="Quantidade"
        ><ui-number
          [testId]="'qtd-' + position()"
          [value]="item().quantity"
          (valueChange)="changed.emit({ quantity: $event })"
      /></ui-field>
      @for (c of costs; track c.key) {
        <ui-field [label]="c.label"
          ><ui-money
            [testId]="c.key + '-' + position()"
            [value]="item()[c.key]"
            (valueChange)="set(c.key, $event)"
        /></ui-field>
      }
    </div>
    <div class="row sum">
      <span
        >Custo real <b>{{ cost().real | money }}</b></span
      ><span
        >Custo líquido <b>{{ cost().net | money }}</b></span
      ><button
        uiButton
        kind="quiet"
        type="button"
        [attr.aria-label]="'Remover ' + item().product.name"
        (click)="removed.emit()"
      >
        Remover
      </button>
    </div>
  </fieldset>`,
  styles:
    'fieldset { margin: 0; padding: 12px 16px 8px; border: 1px solid var(--line); border-radius: 8px; } legend { padding: 0 8px; font-weight: 600; } .line { display: grid; grid-template-columns: repeat(auto-fit, minmax(150px, 1fr)); gap: 12px; align-items: end; } .sum { margin-top: 8px; gap: 24px; } .sum button { margin-left: auto; }',
})
export class PurchaseLine {
  readonly item = input.required<PurchaseItem>();
  readonly position = input.required<number>();
  readonly warning = input<string | null>(null);
  readonly changed = output<Partial<PurchaseItem>>();
  readonly removed = output<void>();
  protected readonly costs = costs;
  protected readonly cost = computed(() => lineCost(this.item()));
  protected set(key: (typeof costs)[number]['key'], value: number | null): void {
    this.changed.emit({ [key]: value });
  }
}

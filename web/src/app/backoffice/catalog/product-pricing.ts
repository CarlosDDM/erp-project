import { ChangeDetectionStrategy, Component, inject, input, output, signal } from '@angular/core';
import type { Schema } from '../../core/api/api';
import { FORMATS } from '../../core/format';
import { Session } from '../../core/session';
import { UI } from '../../ui';
import { PriceForm } from './price-form';

/** Preço, custo e margem de um produto na loja do operador. */
@Component({
  selector: 'app-product-pricing',
  imports: [UI, FORMATS, PriceForm],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<ui-panel [title]="'Preço em ' + session.current.companyName"
      ><p class="tag">{{ pricing().currentPrice | money }}</p>
      <dl>
        <div>
          <dt>Recomendado</dt>
          <dd>{{ pricing().recommendedPrice | money }}</dd>
        </div>
        <div>
          <dt>Margem</dt>
          <dd [class.bad]="(pricing().currentMarginPercent ?? 0) < 0">
            {{ pricing().currentMarginPercent | pct }}
          </dd>
        </div>
        <div>
          <dt>Custo real</dt>
          <dd>{{ pricing().realCost | money }}</dd>
        </div>
        <div>
          <dt>Custo líquido</dt>
          <dd>{{ pricing().netCost | money }}</dd>
        </div>
      </dl>
      <button uiButton kind="secondary" type="button" (click)="changing.set(true)">
        Mudar preço
      </button></ui-panel
    >
    @if (changing()) {
      <ui-dialog title="Mudar preço" [width]="420" (closed)="changing.set(false)"
        ><app-price-form
          [productId]="pricing().productId"
          [current]="pricing().currentPrice"
          [recommended]="pricing().recommendedPrice"
          (saved)="changing.set(false); changed.emit()"
      /></ui-dialog>
    }`,
  styles:
    '.tag { display: inline-block; padding: 6px 18px 6px 40px; background: var(--tag); font: 700 40px/1 var(--display); clip-path: polygon(22px 0, 100% 0, 100% 100%, 22px 100%, 0 50%); } dl { margin: 14px 0; } dl div { display: flex; justify-content: space-between; padding: 7px 0; border-bottom: 1px solid var(--line); } dd { margin: 0; font-weight: 600; }',
})
export class ProductPricing {
  readonly pricing = input.required<Schema['PricingResponse']>();
  readonly changed = output<void>();
  protected readonly session = inject(Session);
  protected readonly changing = signal(false);
}

import { ChangeDetectionStrategy, Component, inject, linkedSignal, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Schema } from '../../../core/api/api';
import { PricingService } from './pricing.service';
import { FORMATS } from '../../../core/format';
import { load } from '../../../core/load';
import { Session } from '../../../core/session';
import { CategorySelect } from '../../../shared/catalog/category-select';
import { UI } from '../../../ui';
import { PriceForm } from './price-form';
import { ProductMarkupForm } from './product-markup-form';

@Component({
  selector: 'app-pricing',
  imports: [UI, FORMATS, FormsModule, CategorySelect, PriceForm, ProductMarkupForm],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles:
    '.filter { align-items: end; margin-bottom: 20px; } hr { margin: 24px 0; border: 0; border-top: 1px solid var(--line); }',
  template: `<ui-page-header
      title="Preços"
      [text]="
        'Custos e preços de ' +
        session.current.companyName +
        '. O recomendado é o custo líquido mais o markup.'
      "
    />
    <ui-panel
      ><form class="grid filter" (submit)="$event.preventDefault(); search.set(text().trim())">
        <ui-field label="Buscar"
          ><input
            name="search"
            maxlength="100"
            placeholder="Nome ou código de barras"
            [(ngModel)]="text" /></ui-field
        ><ui-field label="Categoria"><app-category-select [(value)]="category" /></ui-field>
        <label class="check"
          ><input type="checkbox" name="below" [(ngModel)]="below" /> Só abaixo do
          recomendado</label
        >
        <div><button uiButton kind="secondary">Buscar</button></div>
      </form>
      <ui-load [of]="prices">
        @if (prices.data(); as list) {
          @if (list.items.length) {
            <div class="scroll">
              <table>
                <thead>
                  <tr>
                    <th>Produto</th>
                    <th class="num">Custo real</th>
                    <th class="num">Custo líquido</th>
                    <th class="num">Preço</th>
                    <th class="num">Margem</th>
                    <th class="num">Markup</th>
                    <th class="num">Markup alvo</th>
                    <th class="num">Recomendado</th>
                    <th><span class="soft">Ações</span></th>
                  </tr>
                </thead>
                <tbody>
                  @for (p of list.items; track p.productId) {
                    <tr>
                      <td class="strong">{{ p.productName }}</td>
                      <td class="num">{{ p.realCost | money }}</td>
                      <td class="num">{{ p.netCost | money }}</td>
                      <td class="num">{{ p.currentPrice | money }}</td>
                      <td class="num" [class.bad]="(p.currentMarginPercent ?? 0) < 0">
                        {{ p.currentMarginPercent | pct }}
                      </td>
                      <td class="num">{{ p.currentMarkupPercent | pct }}</td>
                      <td class="num">
                        {{ p.targetMarkupPercent | pct }}
                        @if (p.targetMarkupSource) {
                          <div class="soft">{{ p.targetMarkupSource | label }}</div>
                        }
                      </td>
                      <td
                        class="num strong"
                        [class.bad]="(p.recommendedPrice ?? 0) > (p.currentPrice ?? 0)"
                      >
                        {{ p.recommendedPrice | money }}
                      </td>
                      <td class="num">
                        <button
                          uiButton
                          kind="quiet"
                          type="button"
                          [attr.aria-label]="'Mudar preço de ' + p.productName"
                          (click)="changing.set(p)"
                        >
                          Mudar preço
                        </button>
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
                below() ? 'Nenhum preço abaixo do recomendado.' : 'Nenhum produto com esse filtro.'
              "
            />
          }
        }</ui-load
    ></ui-panel>
    @if (changing(); as p) {
      <ui-dialog [title]="p.productName" [width]="420" (closed)="changing.set(null)"
        ><app-price-form
          [productId]="p.productId"
          [current]="p.currentPrice"
          [recommended]="p.recommendedPrice"
          (saved)="changing.set(null); prices.reload()" />
        <hr />
        <app-product-markup-form [product]="p" (saved)="changing.set(null); prices.reload()"
      /></ui-dialog>
    }`,
})
export class Pricing {
  private readonly pricingService = inject(PricingService);
  protected readonly session = inject(Session);
  protected readonly size = 20;
  protected readonly text = signal('');
  protected readonly search = signal('');
  protected readonly category = signal<number | null>(null);
  protected readonly below = signal(false);
  protected readonly page = linkedSignal(() => {
    this.search();
    this.category();
    this.below();
    return 1;
  });
  protected readonly changing = signal<Schema['PricingResponse'] | null>(null);
  protected readonly prices = load(
    () => ({
      CompanyId: this.session.companyId(),
      Search: this.search(),
      CategoryId: this.category() ?? undefined,
      OnlyBelowRecommended: this.below(),
      Page: this.page(),
      PageSize: this.size,
    }),
    (query) => this.pricingService.list(query),
  );
}

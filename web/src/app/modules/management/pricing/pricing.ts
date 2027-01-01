import { ChangeDetectionStrategy, Component, inject, linkedSignal, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import type { Schema } from '../../../core/api/api';
import { FORMATS } from '../../../core/format';
import { load } from '../../../core/load';
import { Session } from '../../../core/session';
import { CategorySelect } from '../../../shared/catalog/category-select';
import { UI } from '../../../ui';
import { PriceBar } from './price-bar';
import { PriceForm } from './price-form';
import { PricingService } from './pricing.service';
import { ProductMarkupForm } from './product-markup-form';

type Row = Schema['PricingResponse'];

@Component({
  selector: 'app-pricing',
  imports: [UI, FORMATS, FormsModule, CategorySelect, PriceBar, PriceForm, ProductMarkupForm],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<ui-page-header
      title="Preços"
      [text]="'O que cada venda deixa em ' + session.current.companyName + '.'"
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
      <p class="key" aria-hidden="true">
        <i class="cost"></i>Custo<i class="profit"></i>Lucro<i class="mark"></i>Preço recomendado
      </p>
      <ui-load [of]="prices">
        @if (prices.data(); as list) {
          @if (list.items.length) {
            <div class="scroll">
              <table class="cards">
                <thead>
                  <tr>
                    <th>Produto</th>
                    <th class="num">Preço</th>
                    <th>De cada venda</th>
                    <th class="num">Margem</th>
                    <th class="num">Recomendado</th>
                    <th><span class="soft">Ações</span></th>
                  </tr>
                </thead>
                <tbody>
                  @for (p of list.items; track p.productId) {
                    <tr>
                      <td class="strong name">{{ p.productName }}</td>
                      <td class="num price">
                        @if (p.currentPrice !== null) {
                          <b class="tag">{{ p.currentPrice | money }}</b>
                        } @else {
                          <span class="soft">Sem preço</span>
                        }
                      </td>
                      <td class="split">
                        <app-price-bar
                          [cost]="p.netCost"
                          [realCost]="p.realCost"
                          [price]="p.currentPrice"
                          [recommended]="p.recommendedPrice"
                        />
                      </td>
                      <td class="num" data-label="Margem">
                        <b class="big" [class.bad]="(p.currentMarginPercent ?? 0) < 0">{{
                          p.currentMarginPercent | pct
                        }}</b>
                        @if (p.currentMarkupPercent !== null) {
                          <div class="soft">markup {{ p.currentMarkupPercent | pct }}</div>
                        }
                      </td>
                      <td class="num" data-label="Recomendado">
                        <b class="big">{{ p.recommendedPrice | money }}</b>
                        @if (missing(p); as value) {
                          <div class="bad strong">faltam {{ value | money }}</div>
                        }
                        @if (p.targetMarkupPercent !== null) {
                          <div class="soft">
                            markup {{ p.targetMarkupPercent | pct }} {{ source(p) }}
                          </div>
                        }
                      </td>
                      <td class="num action">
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
      <ui-dialog [title]="p.productName" [width]="440" (closed)="changing.set(null)"
        ><app-price-form
          [productId]="p.productId"
          [current]="p.currentPrice"
          [recommended]="p.recommendedPrice"
          (saved)="saved()" />
        <hr />
        <app-product-markup-form [product]="p" (saved)="saved()"
      /></ui-dialog>
    }`,
  styles: `
    .filter {
      align-items: end;
      margin-bottom: 18px;
    }
    hr {
      margin: 24px 0;
      border: 0;
      border-top: 1px solid var(--line);
    }
    .key {
      display: flex;
      align-items: center;
      gap: 8px;
      margin-bottom: 6px;
      font-size: 15px;
      color: var(--soft);
    }
    .key i {
      width: 18px;
      height: 12px;
    }
    .key i:not(:first-child) {
      margin-left: 14px;
    }
    .key .cost {
      background: var(--blue);
    }
    .key .profit {
      background: var(--tag);
    }
    .key .mark {
      width: 3px;
      height: 18px;
      background: var(--ink);
    }
    td {
      padding-block: 14px;
    }
    .name {
      min-width: 150px;
      text-wrap: balance;
    }
    .big {
      font: 700 24px/1.1 var(--display);
    }
    .tag {
      display: inline-block;
      padding: 4px 12px;
      background: var(--tag);
      font: 700 24px/1.1 var(--display);
    }
    td .soft,
    td .bad.strong {
      font-size: 14px;
    }
    /* No celular cada produto vira um bloco: rolar a tabela de lado escondia o lucro e a ação. */
    @media (max-width: 600px) {
      .cards,
      .cards tbody,
      .cards td {
        display: block;
      }
      .cards thead {
        display: none;
      }
      .cards tr {
        display: grid;
        grid-template-columns: 1fr auto;
        align-items: start;
        gap: 12px;
        padding: 16px 0;
        border-bottom: 1px solid var(--line);
      }
      .cards td {
        padding: 0;
        border: 0;
      }
      .cards .split,
      .cards .action {
        grid-column: 1 / -1;
      }
      .cards td[data-label]::before {
        content: attr(data-label);
        display: block;
        font-size: 14px;
        color: var(--soft);
      }
      .cards .num .soft {
        white-space: normal;
      }
      .cards td[data-label='Margem'] {
        text-align: left;
      }
    }
  `,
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
  protected readonly changing = signal<Row | null>(null);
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

  /** Quanto falta para chegar ao recomendado. */
  protected missing(p: Row): number {
    return p.recommendedPrice !== null && p.currentPrice !== null
      ? Math.max(0, Math.round((p.recommendedPrice - p.currentPrice) * 100) / 100)
      : 0;
  }
  protected source(p: Row): string {
    return (
      {
        Product: 'do produto',
        Category: 'da categoria',
        Section: 'da seção',
        Department: 'do departamento',
      }[p.targetMarkupSource ?? ''] ?? ''
    );
  }
  protected saved(): void {
    this.changing.set(null);
    this.prices.reload();
  }
}

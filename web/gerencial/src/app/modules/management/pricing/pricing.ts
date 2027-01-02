import {
  ChangeDetectionStrategy,
  Component,
  inject,
  input,
  linkedSignal,
  signal,
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import type { Schema } from '../../../core/api/api';
import { FORMATS } from '@erp/comum/core/format';
import { load } from '@erp/comum/core/load';
import { Session } from '@erp/comum/core/session';
import { CategorySelect } from '../../../shared/catalog/category-select';
import { UI } from '@erp/comum/ui';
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
      [text]="'Custo, lucro e preço recomendado em ' + session.current.companyName + '.'"
    />
    <ui-filters>
      <ui-search
        label="Buscar produto"
        placeholder="Nome ou código de barras"
        [value]="search()"
        (valueChange)="search.set($event)"
      />
      <ui-field label="Categoria"
        ><app-category-select empty="Departamento" [(value)]="category"
      /></ui-field>
      <label class="check"
        ><input type="checkbox" [ngModel]="below()" (ngModelChange)="below.set($event)" /> Só abaixo
        do recomendado</label
      >
    </ui-filters>
    <p class="key" aria-hidden="true">
      <i class="cost"></i>Custo<i class="profit"></i>Lucro<i class="mark"></i>Preço recomendado
    </p>
    <ui-load [of]="prices">
      @if (prices.data(); as list) {
        @if (list.items.length) {
          <div class="box">
            <table class="list">
              <thead>
                <tr>
                  <th>Produto</th>
                  <th class="num">Preço</th>
                  <th>Custo e lucro</th>
                  <th class="num">Margem</th>
                  <th class="num">Recomendado</th>
                  <th><span class="sr-only">Ações</span></th>
                </tr>
              </thead>
              <tbody>
                @for (p of list.items; track p.productId) {
                  <tr uiRow>
                    <th class="m-title">{{ p.productName }}</th>
                    <td class="num strong m-value">
                      @if (p.currentPrice !== null) {
                        {{ p.currentPrice | money }}
                      } @else {
                        <span class="bad">Sem preço</span>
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
                      <span
                        ><b [class.bad]="(p.currentMarginPercent ?? 0) < 0">{{
                          p.currentMarginPercent | pct
                        }}</b>
                        @if (p.currentMarkupPercent !== null) {
                          <small class="soft">markup {{ p.currentMarkupPercent | pct }}</small>
                        }
                      </span>
                    </td>
                    <td class="num" data-label="Recomendado">
                      <span
                        ><b>{{ p.recommendedPrice | money }}</b>
                        @if (missing(p); as value) {
                          <small class="bad strong">faltam {{ value | money }}</small>
                        }
                        @if (p.targetMarkupPercent !== null) {
                          <small class="soft">
                            markup {{ p.targetMarkupPercent | pct }} {{ source(p) }}
                          </small>
                        }
                      </span>
                    </td>
                    <td class="num m-menu">
                      <button
                        uiButton
                        kind="secondary"
                        type="button"
                        data-open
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
      }
    </ui-load>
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
    hr {
      margin: 24px 0;
      border: 0;
      border-top: 1px solid var(--line);
    }
    .key {
      display: flex;
      align-items: center;
      gap: 8px;
      margin-bottom: 8px;
      font-size: 14px;
      color: var(--soft);
    }
    .key i {
      width: 14px;
      height: 10px;
      border-radius: 2px;
    }
    .key i:not(:first-child) {
      margin-left: 14px;
    }
    .key .cost {
      background: var(--action);
    }
    .key .profit {
      background: var(--green);
    }
    .key .mark {
      width: 3px;
      height: 16px;
      background: var(--ink);
    }
    td {
      padding-block: 10px;
    }
    td[data-label] > span {
      display: block;
    }
    small {
      display: block;
      font-size: 13px;
    }
    small.soft {
      white-space: normal;
    }
  `,
})
export class Pricing {
  private readonly pricingService = inject(PricingService);
  protected readonly session = inject(Session);
  protected readonly size = 20;
  /** Vêm do endereço, para o resumo levar direto ao que resolver. */
  readonly busca = input<string>();
  readonly abaixo = input<string>();
  protected readonly search = linkedSignal(() => this.busca() ?? '');
  protected readonly category = signal<number | null>(null);
  protected readonly below = linkedSignal(() => this.abaixo() === '1');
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

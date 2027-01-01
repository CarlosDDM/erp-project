import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { FORMATS } from '../../../core/format';
import { createTask } from '../../../core/task';
import { FlatCategory, flatten } from '../../../shared/catalog/category-tree';
import { Lookups } from '../../../shared/stores/lookups';
import { UI } from '../../../ui';
import { PricingService } from './pricing.service';

interface Row {
  category: FlatCategory;
  /** O que vale de fato e de onde vem. */ effective: number | null;
  from: string | null;
}

/** Markup por departamento, seção e categoria. As categorias em si são criadas no Catálogo. */
@Component({
  selector: 'app-markups',
  imports: [UI, FORMATS],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<ui-page-header
      title="Markup por categoria"
      text="Quanto somar ao custo para chegar ao preço. Cada nível vale para tudo abaixo dele, até outro definir o seu."
    />
    <ui-panel
      ><ui-filters
        ><ui-field label="Simular com custo de"
          ><ui-money testId="simular" [(value)]="sample" /></ui-field
      ></ui-filters>
      <ui-load [of]="tree">
        @if (rows().length) {
          <div class="scroll">
            <table class="cards">
              <thead>
                <tr>
                  <th>Categoria</th>
                  <th class="num">Markup</th>
                  <th>Do custo ao preço</th>
                  <th class="num">Preço recomendado</th>
                  <th><span class="soft">Ações</span></th>
                </tr>
              </thead>
              <tbody>
                @for (r of rows(); track r.category.id) {
                  <tr [class.top]="!r.category.depth">
                    <td [style.padding-left.px]="r.category.depth * 28">
                      <span class="name">{{ r.category.name }}</span>
                      <div class="soft">{{ r.category.node.level | label }}</div>
                    </td>
                    <td class="num">
                      <b class="value" [class.own]="r.from === null && r.effective !== null">{{
                        r.effective | pct
                      }}</b>
                      @if (r.from) {
                        <div class="soft">herda de {{ r.from }}</div>
                      }
                    </td>
                    <td class="wide split">
                      @if (r.effective !== null) {
                        <div class="bar" aria-hidden="true">
                          <i class="cost" [style.width.%]="10000 / (100 + top())"></i
                          ><i
                            class="profit"
                            [style.width.%]="(r.effective * 100) / (100 + top())"
                          ></i>
                        </div>
                      } @else {
                        <span class="soft">Sem markup, sem preço recomendado.</span>
                      }
                    </td>
                    <td data-label="Preço recomendado">
                      <b class="price">{{ priceOf(r) | money }}</b>
                    </td>
                    <td class="num">
                      <button
                        uiButton
                        kind="quiet"
                        type="button"
                        [attr.aria-label]="'Mudar markup de ' + r.category.name"
                        (click)="open(r.category)"
                      >
                        Mudar markup
                      </button>
                    </td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
        } @else {
          <ui-empty text="Ainda não há categorias. Elas são criadas no Catálogo." />
        }</ui-load
    ></ui-panel>
    @if (editing(); as c) {
      <ui-dialog [title]="c.name" [width]="400" (closed)="editing.set(null)"
        ><form class="stack" (submit)="$event.preventDefault(); save(c)">
          <ui-field
            label="Markup (%)"
            [hint]="
              c.depth
                ? 'Vazio herda do nível acima.'
                : 'Vazio deixa o departamento sem preço recomendado.'
            "
            ><ui-number [decimals]="2" testId="markup" [(value)]="markup" /></ui-field
          ><button uiButton [busy]="task.busy()">Salvar markup</button>
        </form></ui-dialog
      >
    }`,
  styles: `
    .top td {
      padding-top: 20px;
    }
    .name {
      font-weight: 500;
    }
    .top .name {
      font: 700 21px/1.2 var(--display);
    }
    td .soft {
      font-size: 14px;
    }
    td[data-label] {
      text-align: right;
      white-space: nowrap;
    }
    .value {
      display: inline-block;
      padding: 3px 10px;
      border: 1px dashed #8b8f9c;
      color: var(--soft);
      font: 700 20px/1.1 var(--display);
    }
    .value.own {
      border: 1px solid var(--tag);
      background: var(--tag);
      color: var(--ink);
    }
    .wide {
      width: 38%;
      min-width: 200px;
    }
    .bar {
      display: flex;
      height: 16px;
    }
    .bar i {
      height: 100%;
    }
    .cost {
      background: var(--blue);
    }
    .profit {
      background: var(--tag);
    }
    .price {
      font: 700 22px/1.1 var(--display);
    }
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
        align-items: center;
        gap: 10px 12px;
        padding: 14px 0;
        border-bottom: 1px solid var(--line);
      }
      .cards td {
        padding-block: 0;
        padding-right: 0;
        border: 0;
      }
      .cards .split {
        grid-column: 1 / -1;
        width: auto;
      }
      .cards td[data-label] {
        text-align: left;
      }
      .cards td[data-label]::before {
        content: attr(data-label);
        display: block;
        font-size: 14px;
        color: var(--soft);
      }
    }
  `,
})
export class Markups {
  private readonly pricingService = inject(PricingService);
  private readonly lookups = inject(Lookups);
  protected readonly task = createTask();
  protected readonly tree = this.lookups.categories();
  protected readonly editing = signal<FlatCategory | null>(null);
  protected readonly markup = signal<number | null>(null);
  protected readonly sample = signal<number | null>(10);
  /** O maior markup define a escala das barras. */
  protected readonly top = computed(() => Math.max(1, ...this.rows().map((r) => r.effective ?? 0)));

  protected readonly rows = computed<Row[]>(() => {
    const done = new Map<number, { value: number | null; from: string | null }>();
    // A lista vem de cima para baixo: o nível acima já foi resolvido quando chega a vez do filho.
    return flatten(this.tree.data() ?? []).map((category) => {
      const own = category.node.markupPercent;
      const above = category.parentId === null ? undefined : done.get(category.parentId);
      const value = own ?? above?.value ?? null;
      done.set(category.id, { value, from: own !== null ? category.name : (above?.from ?? null) });
      return {
        category,
        effective: value,
        from: own === null && value !== null ? above!.from : null,
      };
    });
  });

  protected priceOf(row: Row): number | null {
    return row.effective === null || this.sample() === null
      ? null
      : Math.round(this.sample()! * (100 + row.effective)) / 100;
  }

  protected open(category: FlatCategory): void {
    this.markup.set(category.node.markupPercent);
    this.editing.set(category);
  }

  protected async save(c: FlatCategory): Promise<void> {
    if (
      !(await this.task.run(
        () => this.pricingService.setCategoryMarkup(c.id, c.name, c.parentId, this.markup()),
        'Markup salvo.',
      ))
    )
      return;
    this.editing.set(null);
    this.lookups.refresh('categories');
  }
}

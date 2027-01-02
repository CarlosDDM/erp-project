import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { FORMATS } from '@erp/comum/core/format';
import { createTask } from '@erp/comum/core/task';
import { FlatCategory, flatten } from '../../../shared/catalog/category-tree';
import { departmentColor } from '@erp/comum/catalog/departments';
import { Lookups } from '../../../shared/stores/lookups';
import { UI } from '@erp/comum/ui';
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
    <ui-filters
      ><ui-field class="labeled" label="Simular com custo de"
        ><ui-money testId="simular" [(value)]="sample" /></ui-field
    ></ui-filters>
    <ui-load [of]="tree">
      @if (rows().length) {
        <div class="box">
          <table class="list">
            <thead>
              <tr>
                <th>Categoria</th>
                <th class="num">Markup</th>
                <th>Do custo ao preço</th>
                <th class="num">Preço recomendado</th>
                <th><span class="sr-only">Ações</span></th>
              </tr>
            </thead>
            <tbody>
              @for (r of rows(); track r.category.id) {
                <tr uiRow [class.top]="!r.category.depth">
                  <th class="m-title" [style.--depth]="r.category.depth">
                    <span class="name">
                      @if (!r.category.depth) {
                        <i aria-hidden="true" [style.background]="color(r.category.id)"></i>
                      }
                      {{ r.category.name }}</span
                    >
                    <small class="soft">{{ r.category.node.level | label }}</small>
                  </th>
                  <td class="num m-value">
                    <b [class.soft]="r.from !== null">{{ r.effective | pct }}</b>
                    @if (r.from) {
                      <small class="soft">herda de {{ r.from }}</small>
                    }
                  </td>
                  <td class="split">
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
                  <td class="num" data-label="Preço recomendado">
                    <b>{{ priceOf(r) | money }}</b>
                  </td>
                  <td class="num m-menu">
                    <button
                      uiButton
                      kind="secondary"
                      type="button"
                      data-open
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
      }
    </ui-load>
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
    th {
      padding-left: calc(12px + var(--depth, 0) * 28px);
    }
    .name {
      display: flex;
      align-items: center;
      gap: 8px;
    }
    .top .name {
      font-weight: 600;
    }
    .name i {
      width: 10px;
      height: 10px;
      border-radius: 2px;
    }
    small {
      display: block;
      font-size: 13px;
      font-weight: 400;
    }
    .split {
      width: 34%;
      min-width: 160px;
    }
    .bar {
      display: flex;
      height: 10px;
    }
    .bar i {
      height: 100%;
    }
    .cost {
      background: var(--action);
    }
    .profit {
      background: var(--green);
    }
    @media (max-width: 600px) {
      th {
        padding-left: calc(var(--depth, 0) * 16px) !important;
      }
      .split {
        min-width: 0;
      }
    }
  `,
})
export class Markups {
  private readonly pricingService = inject(PricingService);
  private readonly lookups = inject(Lookups);
  protected readonly task = createTask();
  protected readonly color = departmentColor;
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

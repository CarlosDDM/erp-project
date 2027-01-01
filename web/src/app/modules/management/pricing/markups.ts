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
      text="O markup de um nível vale para tudo abaixo dele, até outro nível definir o seu."
    />
    <ui-panel
      ><ui-load [of]="tree">
        @if (rows().length) {
          <div class="scroll">
            <table>
              <thead>
                <tr>
                  <th>Categoria</th>
                  <th>Nível</th>
                  <th class="num">Markup próprio</th>
                  <th class="num">Vale</th>
                  <th><span class="soft">Ações</span></th>
                </tr>
              </thead>
              <tbody>
                @for (r of rows(); track r.category.id) {
                  <tr>
                    <td
                      [style.padding-left.px]="r.category.depth * 28"
                      [class.strong]="!r.category.depth"
                    >
                      {{ r.category.name }}
                    </td>
                    <td>{{ r.category.node.level | label }}</td>
                    <td class="num">{{ r.category.node.markupPercent | pct }}</td>
                    <td class="num">
                      <b>{{ r.effective | pct }}</b>
                      @if (r.from) {
                        <div class="soft">herda de {{ r.from }}</div>
                      }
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
})
export class Markups {
  private readonly pricingService = inject(PricingService);
  private readonly lookups = inject(Lookups);
  protected readonly task = createTask();
  protected readonly tree = this.lookups.categories();
  protected readonly editing = signal<FlatCategory | null>(null);
  protected readonly markup = signal<number | null>(null);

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

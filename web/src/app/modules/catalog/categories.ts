import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { CategoriesService } from './categories.service';
import { FORMATS } from '../../core/format';
import { createTask } from '../../core/task';
import { FlatCategory, flatten } from '../../shared/catalog/category-tree';
import { Lookups } from '../../shared/stores/lookups';
import { UI } from '../../ui';
import { Confirm } from '../../ui/confirm';

const CHILD = ['seção', 'categoria'];

@Component({
  selector: 'app-categories',
  imports: [UI, FORMATS, FormsModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<ui-page-header
      title="Categorias"
      text="O markup de um nível vale para tudo abaixo dele, até outro nível definir o seu."
      ><button uiButton type="button" (click)="create(null)">
        Novo departamento
      </button></ui-page-header
    >
    <ui-panel
      ><ui-load [of]="tree">
        @if (rows().length) {
          <div class="scroll">
            <table>
              <thead>
                <tr>
                  <th>Nome</th>
                  <th>Nível</th>
                  <th class="num">Markup</th>
                  <th><span class="soft">Ações</span></th>
                </tr>
              </thead>
              <tbody>
                @for (c of rows(); track c.id) {
                  <tr>
                    <td [style.padding-left.px]="c.depth * 28" [class.strong]="!c.depth">
                      {{ c.name }}
                    </td>
                    <td>{{ c.node.level | label }}</td>
                    <td class="num">{{ c.node.markupPercent | pct }}</td>
                    <td class="num">
                      @if (c.depth < 2) {
                        <button
                          uiButton
                          kind="quiet"
                          type="button"
                          [attr.aria-label]="'Nova ' + child[c.depth] + ' em ' + c.name"
                          (click)="create(c)"
                        >
                          Nova {{ child[c.depth] }}
                        </button>
                      }
                      <button
                        uiButton
                        kind="quiet"
                        type="button"
                        [attr.aria-label]="'Editar ' + c.name"
                        (click)="edit(c)"
                      >
                        Editar</button
                      ><button
                        uiButton
                        kind="quiet"
                        type="button"
                        [attr.aria-label]="'Excluir ' + c.name"
                        (click)="remove(c)"
                      >
                        Excluir
                      </button>
                    </td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
        } @else {
          <ui-empty text="Comece pelos departamentos, como Mercearia ou Limpeza." />
        }</ui-load
    ></ui-panel>
    @if (form(); as f) {
      <ui-dialog [title]="f.title" [width]="420" (closed)="form.set(null)"
        ><form class="stack" (ngSubmit)="save()">
          <ui-field label="Nome"><input name="name" maxlength="80" [(ngModel)]="name" /></ui-field>
          @if (f.parents.length) {
            <ui-field label="Dentro de"
              ><select name="parent" [(ngModel)]="parent">
                @for (p of f.parents; track p.id) {
                  <option [ngValue]="p.id">{{ p.path }}</option>
                }
              </select></ui-field
            >
          }
          <ui-field label="Markup (%)" hint="Opcional. Vazio herda do nível acima."
            ><ui-number [decimals]="2" testId="markup" [(value)]="markup" /></ui-field
          ><button uiButton [busy]="task.busy()" [disabled]="!name().trim()">Salvar</button>
        </form></ui-dialog
      >
    }`,
})
export class Categories {
  private readonly categoriesService = inject(CategoriesService);
  private readonly lookups = inject(Lookups);
  private readonly confirm = inject(Confirm);
  protected readonly task = createTask();
  protected readonly child = CHILD;
  protected readonly tree = this.lookups.categories();
  protected readonly rows = computed(() => flatten(this.tree.data() ?? []));
  protected readonly form = signal<{
    id: number | null;
    title: string;
    parents: FlatCategory[];
  } | null>(null);
  protected readonly name = signal('');
  protected readonly parent = signal<number | null>(null);
  protected readonly markup = signal<number | null>(null);

  protected create(parent: FlatCategory | null): void {
    this.name.set('');
    this.markup.set(null);
    this.parent.set(parent?.id ?? null);
    this.form.set({
      id: null,
      title: parent ? `Nova ${CHILD[parent.depth]} em ${parent.name}` : 'Novo departamento',
      parents: [],
    });
  }

  protected edit(c: FlatCategory): void {
    this.name.set(c.name);
    this.markup.set(c.node.markupPercent);
    this.parent.set(c.parentId);
    this.form.set({
      id: c.id,
      title: `Editar ${c.name}`,
      parents: this.rows().filter((r) => r.depth === c.depth - 1),
    });
  }

  protected async save(): Promise<void> {
    const body = {
      name: this.name().trim(),
      parentCategoryId: this.parent(),
      markupPercent: this.markup(),
    };
    const id = this.form()!.id;
    if (
      await this.task.run(
        () => (id ? this.categoriesService.update(id, body) : this.categoriesService.create(body)),
        'Categoria salva.',
      )
    ) {
      this.form.set(null);
      this.lookups.refresh('categories');
    }
  }

  protected async remove(c: FlatCategory): Promise<void> {
    if (
      !(await this.confirm.ask({
        title: `Excluir ${c.name}?`,
        text: 'Só é possível excluir o que não tem níveis abaixo nem produtos.',
        action: 'Excluir',
        danger: true,
      }))
    )
      return;
    if (await this.task.run(() => this.categoriesService.remove(c.id), 'Categoria excluída.'))
      this.lookups.refresh('categories');
  }
}

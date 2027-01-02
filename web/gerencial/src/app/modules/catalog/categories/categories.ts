import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { CategoriesService } from './categories.service';
import { FORMATS } from '@erp/comum/core/format';
import { createTask } from '@erp/comum/core/task';
import { FlatCategory, flatten } from '../../../shared/catalog/category-tree';
import { departmentColor } from '@erp/comum/catalog/departments';
import { Lookups } from '../../../shared/stores/lookups';
import { UI } from '@erp/comum/ui';
import { Confirm } from '@erp/comum/ui/confirm';

const CHILD = ['seção', 'categoria'];

@Component({
  selector: 'app-categories',
  imports: [UI, FORMATS, FormsModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<ui-page-header
      title="Categorias"
      text="Departamentos, seções e categorias organizam os produtos no PDV e nos relatórios."
      ><button uiButton type="button" (click)="create(null)">
        Novo departamento
      </button></ui-page-header
    >
    <ui-load [of]="tree">
      @if (rows().length) {
        <div class="box">
          <table class="list">
            <thead>
              <tr>
                <th>Nome</th>
                <th>Nível</th>
                <th><span class="sr-only">Ações</span></th>
              </tr>
            </thead>
            <tbody>
              @for (c of rows(); track c.id) {
                <tr uiRow [class.top]="!c.depth">
                  <th class="m-title" [style.--depth]="c.depth">
                    <button type="button" class="name" data-open (click)="edit(c)">
                      @if (!c.depth) {
                        <i aria-hidden="true" [style.background]="color(c.id)"></i>
                      }
                      {{ c.name }}
                    </button>
                  </th>
                  <td class="soft m-sub">{{ c.node.level | label }}</td>
                  <td class="num m-menu">
                    <ui-menu [label]="'Mais ações de ' + c.name">
                      @if (c.depth < 2) {
                        <button role="menuitem" type="button" (click)="create(c)">
                          Nova {{ child[c.depth] }}
                        </button>
                      }
                      <button role="menuitem" type="button" (click)="edit(c)">Editar</button>
                      <button role="menuitem" type="button" class="bad" (click)="remove(c)">
                        Excluir
                      </button>
                    </ui-menu>
                  </td>
                </tr>
              }
            </tbody>
          </table>
        </div>
      } @else {
        <ui-empty text="Comece pelos departamentos, como Mercearia ou Limpeza." />
      }
    </ui-load>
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
          <button uiButton [busy]="task.busy()" [disabled]="!name().trim()">Salvar</button>
        </form></ui-dialog
      >
    }`,
  styles: `
    th {
      padding-left: calc(12px + var(--depth, 0) * 28px);
    }
    .top .name {
      font-weight: 600;
    }
    .name {
      display: inline-flex;
      align-items: center;
      gap: 8px;
      min-height: 40px;
      padding: 0;
      border: 0;
      background: none;
      color: inherit;
      font: inherit;
      text-align: left;
      cursor: pointer;
    }
    i {
      width: 10px;
      height: 10px;
      border-radius: 2px;
    }
    @media (max-width: 600px) {
      th {
        padding-left: calc(var(--depth, 0) * 20px) !important;
      }
    }
  `,
})
export class Categories {
  private readonly categoriesService = inject(CategoriesService);
  private readonly lookups = inject(Lookups);
  private readonly confirm = inject(Confirm);
  protected readonly task = createTask();
  protected readonly child = CHILD;
  protected readonly color = departmentColor;
  protected readonly tree = this.lookups.categories();
  protected readonly rows = computed(() => flatten(this.tree.data() ?? []));
  protected readonly form = signal<{
    id: number | null;
    title: string;
    parents: FlatCategory[];
  } | null>(null);
  protected readonly name = signal('');
  protected readonly parent = signal<number | null>(null);
  /** Definido na Gestão. A API troca a categoria inteira, então o valor atual volta sem mudar. */
  private markup: number | null = null;

  protected create(parent: FlatCategory | null): void {
    this.name.set('');
    this.markup = null;
    this.parent.set(parent?.id ?? null);
    this.form.set({
      id: null,
      title: parent ? `Nova ${CHILD[parent.depth]} em ${parent.name}` : 'Novo departamento',
      parents: [],
    });
  }

  protected edit(c: FlatCategory): void {
    this.name.set(c.name);
    this.markup = c.node.markupPercent;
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
      markupPercent: this.markup,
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

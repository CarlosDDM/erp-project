import {
  ChangeDetectionStrategy,
  Component,
  EnvironmentInjector,
  computed,
  inject,
  input,
  runInInjectionContext,
  signal,
  untracked,
} from '@angular/core';
import { RouterLink } from '@angular/router';
import { from, switchMap } from 'rxjs';
import { load } from '@erp/comum/core/load';
import type { AppModule } from '@erp/comum/core/modules';
import { byRank } from '../shared/todo/rules';
import { UI } from '@erp/comum/ui';

/**
 * "Para resolver" de todos os módulos permitidos. Cada um é carregado à parte: a falha de um não esconde os
 * avisos dos outros.
 */
@Component({
  selector: 'app-home-todos',
  imports: [UI, RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<ui-panel title="Para resolver">
    @if (list().length) {
      <ul>
        @for (t of shown(); track t.title) {
          <li>
            <span
              ><strong>{{ t.title }}</strong
              ><small class="soft">{{ t.note }}</small></span
            >
            @if (t.action; as a) {
              <a [routerLink]="a.link" [queryParams]="a.query ?? {}">{{ a.label }}</a>
            }
          </li>
        }
      </ul>
      @if (shown().length < list().length) {
        <button uiButton kind="secondary" type="button" class="all" (click)="all.set(true)">
          Ver todos
        </button>
      }
    } @else if (loading()) {
      <p class="soft" role="status">Carregando…</p>
    } @else if (!failed().length) {
      <p class="soft">Nada pendente agora.</p>
    }
    @if (failed().length) {
      <div class="error" role="alert">
        <p>Não foi possível conferir: {{ failedNames() }}.</p>
        <button uiButton kind="secondary" type="button" (click)="retry()">Tentar de novo</button>
      </div>
    }
  </ui-panel>`,
  styles: `
    :host {
      display: grid;
    }
    ul {
      display: grid;
      grid-template-columns: minmax(0, 1fr);
      column-gap: 32px;
      margin: 0;
      padding: 0;
      list-style: none;
    }
    @media (min-width: 1600px) {
      ul {
        grid-template-columns: repeat(auto-fill, minmax(340px, 1fr));
      }
    }
    li {
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: 12px;
      padding: 6px 0;
      border-top: 1px solid var(--line);
    }
    li span {
      display: grid;
      grid-template-columns: minmax(0, 1fr);
      min-width: 0;
      overflow-wrap: anywhere;
    }
    strong {
      font-weight: 500;
    }
    small {
      font-size: 14px;
    }
    li a {
      /* Sem isto o link encolhe (min-width: 0 global) e o texto dele passa da borda. */
      flex: none;
      display: inline-flex;
      align-items: center;
      min-height: 44px;
      font-weight: 500;
      white-space: nowrap;
    }
    .all {
      margin-top: 8px;
    }
    .error {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      gap: 12px;
      margin-top: 12px;
      color: var(--red);
    }
  `,
})
export class HomeTodos {
  readonly modules = input.required<AppModule[]>();
  /** Quantos mostrar antes de "Ver todos"; sem limite, todos. */
  readonly limit = input<number>();
  protected readonly all = signal(false);
  private readonly injector = inject(EnvironmentInjector);
  private readonly sources = computed(() =>
    this.modules()
      .filter((m) => m.todos)
      // A busca cria um efeito, que o Angular não aceita nascer dentro de um cálculo.
      .map((module) => ({
        name: module.name,
        items: untracked(() =>
          runInInjectionContext(this.injector, () =>
            load(
              () => true,
              () =>
                from(module.todos!()).pipe(
                  switchMap((file) => runInInjectionContext(this.injector, file.default)),
                ),
            ),
          ),
        ),
      })),
  );

  protected readonly list = computed(() =>
    byRank(this.sources().flatMap((s) => s.items.data() ?? [])),
  );
  protected readonly shown = computed(() =>
    this.all() ? this.list() : this.list().slice(0, this.limit()),
  );
  protected readonly loading = computed(() => this.sources().some((s) => s.items.loading()));
  protected readonly failed = computed(() => this.sources().filter((s) => s.items.error()));
  protected readonly failedNames = computed(() =>
    this.failed()
      .map((s) => s.name)
      .join(', '),
  );

  protected retry(): void {
    for (const source of this.failed()) source.items.reload();
  }
}

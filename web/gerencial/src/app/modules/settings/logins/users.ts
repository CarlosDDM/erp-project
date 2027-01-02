import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import type { Schema } from '../../../core/api/api';
import { load } from '@erp/comum/core/load';
import { createTask } from '@erp/comum/core/task';
import { Lookups } from '../../../shared/stores/lookups';
import { UI } from '@erp/comum/ui';
import { UserAccess } from './user-access';
import { UserForm } from './user-form';
import { UsersService } from './users.service';

type User = Schema['UserResponse'];

@Component({
  selector: 'app-users',
  imports: [UI, FormsModule, UserForm, UserAccess],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<ui-page-header
      title="Logins"
      text="Cada pessoa pode ter um perfil diferente em cada loja."
      ><button uiButton type="button" (click)="editing.set({ user: null })">
        Novo login
      </button></ui-page-header
    >
    <ui-filters
      ><label class="check"
        ><input type="checkbox" [ngModel]="disabled()" (ngModelChange)="disabled.set($event)" />
        Mostrar inativos</label
      ></ui-filters
    >
    <ui-load [of]="users">
      @if (users.data(); as list) {
        @if (list.items.length) {
          <div class="box">
            <table class="list">
              <thead>
                <tr>
                  <th>Nome</th>
                  <th>Login</th>
                  <th>Lojas e perfis</th>
                  <th>Situação</th>
                  <th><span class="sr-only">Ações</span></th>
                </tr>
              </thead>
              <tbody>
                @for (u of list.items; track u.id) {
                  <tr uiRow>
                    <th class="m-title">
                      <button
                        type="button"
                        class="link"
                        data-open
                        (click)="editing.set({ user: u })"
                      >
                        {{ u.name }}
                      </button>
                    </th>
                    <td class="m-sub">{{ u.login }}</td>
                    <td data-label="Lojas e perfis">
                      <span>
                        @for (c of u.companies; track c.companyId) {
                          <span class="pair">{{ c.companyName }}: {{ c.roleName }}</span>
                        }
                      </span>
                    </td>
                    <td class="m-tag">
                      @if (u.isDisabled) {
                        <ui-badge text="Inativo" />
                      }
                    </td>
                    <td class="num m-menu">
                      <ui-menu [label]="'Mais ações de ' + u.name">
                        <button role="menuitem" type="button" (click)="editing.set({ user: u })">
                          Editar
                        </button>
                        <button role="menuitem" type="button" (click)="toggle(u)">
                          {{ u.isDisabled ? 'Ativar' : 'Desativar' }}
                        </button>
                      </ui-menu>
                    </td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
          <ui-pagination [total]="list.totalCount" [size]="size" [(page)]="page" />
        } @else {
          <ui-empty text="Nenhum login cadastrado." />
        }
      }
    </ui-load>
    @if (editing(); as e) {
      <ui-dialog [title]="e.user?.name ?? 'Novo login'" [width]="600" (closed)="editing.set(null)"
        ><app-user-form [user]="e.user" (saved)="editing.set(null); refresh()" />
        @if (e.user; as u) {
          <hr />
          <app-user-access [user]="u" (changed)="editing.set({ user: $event }); refresh()" />
        }
      </ui-dialog>
    }`,
  styles:
    'hr { margin: 24px 0; border: 0; border-top: 1px solid var(--line); } .pair { display: block; }',
})
export class Users {
  private readonly usersService = inject(UsersService);
  private readonly lookups = inject(Lookups);
  private readonly task = createTask();
  protected readonly size = 30;
  protected readonly page = signal(1);
  protected readonly disabled = signal(false);
  protected readonly editing = signal<{ user: User | null } | null>(null);
  protected readonly users = load(
    () => ({ IncludeDisabled: this.disabled(), Page: this.page(), PageSize: this.size }),
    (query) => this.usersService.list(query),
  );

  protected async toggle(u: User): Promise<void> {
    if (
      await this.task.run(
        () => (u.isDisabled ? this.usersService.enable(u.id) : this.usersService.disable(u.id)),
        u.isDisabled ? 'Login ativado.' : 'Login desativado.',
      )
    )
      this.refresh();
  }

  protected refresh(): void {
    this.users.reload();
    this.lookups.refresh('users');
  }
}

import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import { Api, Schema } from '../core/api/api';
import { load } from '../core/load';
import { createTask } from '../core/task';
import { CompanySelect } from '../shared/company-select';
import { Lookups } from '../shared/lookups';
import { UI } from '../ui';

type User = Schema['UserResponse'];

@Component({
  selector: 'app-users',
  imports: [UI, FormsModule, CompanySelect],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<ui-page-header
      title="Usuários"
      text="Cada pessoa pode ter um perfil diferente em cada loja."
      ><button uiButton type="button" (click)="open(null)">Novo usuário</button></ui-page-header
    >
    <label class="check"
      ><input type="checkbox" [(ngModel)]="disabled" /> Mostrar desabilitados</label
    >
    <ui-load [of]="users">
      @if (users.data(); as list) {
        @if (list.items.length) {
          <div class="scroll">
            <table>
              <thead>
                <tr>
                  <th>Nome</th>
                  <th>Usuário</th>
                  <th>Lojas e perfis</th>
                  <th><span class="soft">Ações</span></th>
                </tr>
              </thead>
              <tbody>
                @for (u of list.items; track u.id) {
                  <tr>
                    <td class="strong">
                      {{ u.name }}
                      @if (u.isDisabled) {
                        <ui-badge value="Desabilitado" />
                      }
                    </td>
                    <td>{{ u.login }}</td>
                    <td>
                      @for (c of u.companies; track c.companyId) {
                        <div>{{ c.companyName }}: {{ c.roleName }}</div>
                      }
                    </td>
                    <td class="num">
                      <button
                        uiButton
                        kind="quiet"
                        type="button"
                        [attr.aria-label]="'Editar ' + u.name"
                        (click)="open(u)"
                      >
                        Editar</button
                      ><button
                        uiButton
                        kind="quiet"
                        type="button"
                        [attr.aria-label]="(u.isDisabled ? 'Habilitar ' : 'Desabilitar ') + u.name"
                        (click)="toggle(u)"
                      >
                        {{ u.isDisabled ? 'Habilitar' : 'Desabilitar' }}
                      </button>
                    </td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
          <ui-pagination [total]="list.totalCount" [size]="size" [(page)]="page" />
        } @else {
          <ui-empty text="Nenhum usuário cadastrado." />
        }
      }
    </ui-load>
    @if (editing()) {
      <ui-dialog
        [title]="current()?.name ?? 'Novo usuário'"
        [width]="600"
        (closed)="editing.set(false)"
        ><div class="stack">
          <form class="stack" (ngSubmit)="save()">
            <div class="grid">
              <ui-field label="Nome"
                ><input name="name" maxlength="100" [(ngModel)]="name" /></ui-field
              ><ui-field label="Usuário"
                ><input name="login" maxlength="50" autocomplete="off" [(ngModel)]="login"
              /></ui-field>
              @if (!current()) {
                <ui-field label="Senha" hint="Pelo menos 8 caracteres."
                  ><input
                    name="password"
                    type="password"
                    autocomplete="new-password"
                    [(ngModel)]="password" /></ui-field
                ><ui-field label="Loja"><app-company-select [(value)]="company" /></ui-field
                ><ui-field label="Perfil"
                  ><select name="role" [(ngModel)]="role">
                    @for (r of roles.data(); track r.id) {
                      <option [ngValue]="r.id">{{ r.type }}</option>
                    }
                  </select></ui-field
                >
              }
            </div>
            <div>
              <button uiButton [busy]="task.busy()" [disabled]="!ready()">Salvar usuário</button>
            </div>
          </form>
          @if (current(); as u) {
            <section class="stack">
              <h3>Lojas e perfis</h3>
              <table>
                <tbody>
                  @for (c of u.companies; track c.companyId) {
                    <tr>
                      <td>{{ c.companyName }}</td>
                      <td>
                        <select
                          [attr.aria-label]="'Perfil em ' + c.companyName"
                          [ngModel]="c.roleId"
                          (ngModelChange)="changeRole(c.companyId, $event)"
                        >
                          @for (r of roles.data(); track r.id) {
                            <option [ngValue]="r.id">{{ r.type }}</option>
                          }
                        </select>
                      </td>
                      <td class="num">
                        <button
                          uiButton
                          kind="quiet"
                          type="button"
                          [attr.aria-label]="'Tirar de ' + c.companyName"
                          [disabled]="u.companies.length === 1"
                          (click)="leaveCompany(c.companyId)"
                        >
                          Tirar
                        </button>
                      </td>
                    </tr>
                  }
                </tbody>
              </table>
              <form class="row add" (ngSubmit)="join()">
                <ui-field label="Outra loja"><app-company-select [(value)]="company" /></ui-field
                ><ui-field label="Perfil"
                  ><select name="role" [(ngModel)]="role">
                    @for (r of roles.data(); track r.id) {
                      <option [ngValue]="r.id">{{ r.type }}</option>
                    }
                  </select></ui-field
                ><button uiButton kind="secondary" [disabled]="!company() || !role()">
                  Adicionar à loja
                </button>
              </form>
              <h3>Nova senha</h3>
              <form class="row add" (ngSubmit)="changePassword()">
                <ui-field label="Senha" hint="Pelo menos 8 caracteres."
                  ><input
                    name="password"
                    type="password"
                    autocomplete="new-password"
                    [(ngModel)]="password" /></ui-field
                ><button uiButton kind="secondary" [disabled]="password().length < 8">
                  Trocar senha
                </button>
              </form>
            </section>
          }
        </div></ui-dialog
      >
    }`,
  styles: '.add { align-items: flex-start; } .add button { margin-top: 28px; }',
})
export class Users {
  private readonly api = inject(Api);
  private readonly lookups = inject(Lookups);
  protected readonly task = createTask();
  protected readonly roles = this.lookups.roles();
  protected readonly size = 30;
  protected readonly page = signal(1);
  protected readonly disabled = signal(false);
  protected readonly users = load(
    () => ({ IncludeDisabled: this.disabled(), Page: this.page(), PageSize: this.size }),
    (query) => this.api.get('/api/User', { query }),
  );
  protected readonly editing = signal(false);
  protected readonly current = signal<User | null>(null);
  protected readonly name = signal('');
  protected readonly login = signal('');
  protected readonly password = signal('');
  protected readonly company = signal<number | null>(null);
  protected readonly role = signal<number | null>(null);
  protected readonly ready = computed(
    () =>
      this.name().trim() &&
      this.login().trim() &&
      (this.current() || (this.password().length >= 8 && this.company() && this.role())),
  );

  protected open(u: User | null): void {
    this.current.set(u);
    this.name.set(u?.name ?? '');
    this.login.set(u?.login ?? '');
    this.password.set('');
    this.company.set(null);
    this.role.set(null);
    this.editing.set(true);
  }

  protected async save(): Promise<void> {
    const u = this.current(),
      body = { name: this.name().trim(), login: this.login().trim() };
    const ok = await this.task.run(
      () =>
        u
          ? this.api.put('/api/User/{id}', { path: { id: u.id }, body })
          : this.api.post('/api/User', {
              body: {
                ...body,
                password: this.password(),
                companies: [{ companyId: this.company()!, roleId: this.role()! }],
              },
            }),
      'Usuário salvo.',
    );
    if (ok) {
      this.editing.set(false);
      this.refresh();
    }
  }

  protected async toggle(u: User): Promise<void> {
    const path = { id: u.id };
    if (
      await this.task.run(
        () =>
          u.isDisabled
            ? this.api.patch('/api/User/{id}/enable', { path })
            : this.api.patch('/api/User/{id}/disable', { path }),
        u.isDisabled ? 'Usuário habilitado.' : 'Usuário desabilitado.',
      )
    )
      this.refresh();
  }

  protected join = (): Promise<void> =>
    this.update(
      () =>
        this.api.post('/api/User/{id}/companies', {
          path: { id: this.current()!.id },
          body: { companyId: this.company()!, roleId: this.role()! },
        }),
      'Loja adicionada.',
    );
  protected changeRole = (companyId: number, roleId: number): Promise<void> =>
    this.update(
      () =>
        this.api.put('/api/User/{id}/companies/{companyId}', {
          path: { id: this.current()!.id, companyId },
          body: { roleId },
        }),
      'Perfil alterado.',
    );
  protected leaveCompany = (companyId: number): Promise<void> =>
    this.update(
      () =>
        this.api.delete('/api/User/{id}/companies/{companyId}', {
          path: { id: this.current()!.id, companyId },
        }),
      'Usuário retirado da loja.',
    );
  protected changePassword = (): Promise<void> =>
    this.update(
      () =>
        this.api.put('/api/User/{id}/password', {
          path: { id: this.current()!.id },
          body: { newPassword: this.password() },
        }),
      'Senha trocada.',
    );

  /** Mantém a janela aberta com os dados atualizados. */
  private async update(action: () => Promise<unknown>, message: string): Promise<void> {
    const id = this.current()!.id;
    const ok = await this.task.run(async () => {
      await action();
      this.current.set(await firstValueFrom(this.api.get('/api/User/{id}', { path: { id } })));
    }, message);
    if (ok) {
      this.password.set('');
      this.company.set(null);
      this.role.set(null);
      this.refresh();
    }
  }

  private refresh(): void {
    this.users.reload();
    this.lookups.refresh('users');
  }
}

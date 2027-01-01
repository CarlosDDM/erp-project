import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { AvailableModules } from '../modules';
import { SetupService } from './setup.service';
import { Operator, Session } from '../../core/session';
import { createTask } from '../../core/task';
import { Lookups } from '../../shared/stores/lookups';
import { EntryCard } from '../../shared/entry/entry-card';
import { OperatorForm } from '../../shared/entry/operator-form';
import { UI } from '../../ui';

/** Entrada do Gerencial. Provisória: será trocada pelo login. */
@Component({
  selector: 'app-enter',
  imports: [UI, FormsModule, EntryCard, OperatorForm],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<app-entry-card>
    <ui-load [of]="companies">
      @if (companies.data()?.length && users.data()?.length) {
        <app-operator-form
          [stores]="companies.data()!"
          [operators]="operators()"
          (chosen)="enter($event)"
        />
      } @else if (companies.data() && users.data()) {
        <form class="stack" (ngSubmit)="setup()">
          <h2>Cadastre a primeira loja</h2>
          <ui-field label="Nome da loja"
            ><input name="store" maxlength="100" [(ngModel)]="store"
          /></ui-field>
          <ui-field label="Seu nome"
            ><input name="name" maxlength="100" [(ngModel)]="name"
          /></ui-field>
          <ui-field label="Login"
            ><input name="login" maxlength="50" autocomplete="username" [(ngModel)]="login"
          /></ui-field>
          <ui-field label="Senha" hint="Pelo menos 8 caracteres."
            ><input
              name="password"
              type="password"
              autocomplete="new-password"
              [(ngModel)]="password"
          /></ui-field>
          <button
            uiButton
            [busy]="task.busy()"
            [disabled]="
              !store().trim() || !name().trim() || !login().trim() || password().length < 8
            "
          >
            Criar loja e entrar
          </button>
        </form>
      }
    </ui-load>
  </app-entry-card>`,
  styles: 'h2 { font-size: 17px; }',
})
export class Enter {
  private readonly setupService = inject(SetupService);
  private readonly session = inject(Session);
  private readonly router = inject(Router);
  private readonly modules = inject(AvailableModules);
  private readonly lookups = inject(Lookups);
  protected readonly task = createTask();
  protected readonly companies = this.lookups.companies();
  protected readonly users = this.lookups.users();

  protected readonly operators = computed(() =>
    (this.users.data() ?? []).map((u) => ({
      id: u.id,
      name: u.name,
      companyIds: u.companies.map((c) => c.companyId),
    })),
  );

  protected readonly store = signal('');
  protected readonly name = signal('');
  protected readonly login = signal('');
  protected readonly password = signal('');

  protected enter(operator: Operator): void {
    this.session.enter(operator);
    // Quem só usa um módulo vai direto para ele.
    const list = this.modules.list();
    const only = list.length === 1 && !list[0].app ? list[0].path : 'inicio';
    void this.router.navigateByUrl(`/${only}`);
  }

  protected async setup(): Promise<void> {
    await this.task.run(async () => {
      // Uma tentativa anterior pode ter parado no meio: aproveita o que já foi criado.
      const company =
        this.companies.data()![0] ??
        (await this.setupService.createCompany({ name: this.store().trim(), type: 'Matriz' }));
      this.lookups.refresh('companies');
      const roles = this.lookups.roles().data() ?? [];
      const role =
        roles.find((r) => r.type === 'Administrador') ??
        (await this.setupService.createRole({ type: 'Administrador' }));
      const user = await this.setupService.createUser({
        name: this.name().trim(),
        login: this.login().trim(),
        password: this.password(),
        companies: [{ companyId: company.id, roleId: role.id }],
      });
      this.lookups.refresh('users');
      this.lookups.refresh('roles');
      this.session.enter({
        companyId: company.id,
        companyName: company.name,
        userId: user.id,
        userName: user.name,
      });
      await this.router.navigateByUrl('/inicio');
    }, 'Loja criada.');
  }
}

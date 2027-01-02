import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
  linkedSignal,
  output,
  signal,
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import type { Schema } from '../../../core/api/api';
import { createTask } from '@erp/comum/core/task';
import { CompanySelect } from '../../../shared/stores/company-select';
import { UI } from '@erp/comum/ui';
import { RoleSelect } from '../roles/role-select';
import { UsersService } from './users.service';

/** Nome e login; no cadastro pede também senha, loja e perfil. */
@Component({
  selector: 'app-user-form',
  imports: [UI, FormsModule, CompanySelect, RoleSelect],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<form class="stack" (ngSubmit)="save()">
    <div class="grid">
      <ui-field label="Nome"><input name="name" maxlength="100" [(ngModel)]="name" /></ui-field
      ><ui-field label="Login"
        ><input name="login" maxlength="50" autocomplete="off" [(ngModel)]="login"
      /></ui-field>
      @if (!user()) {
        <ui-field label="Senha" hint="Pelo menos 8 caracteres."
          ><input
            name="password"
            type="password"
            autocomplete="new-password"
            [(ngModel)]="password" /></ui-field
        ><ui-field label="Loja"><app-company-select [(value)]="company" /></ui-field
        ><ui-field label="Perfil"><app-role-select [(value)]="role" /></ui-field>
      }
    </div>
    <div><button uiButton [busy]="task.busy()" [disabled]="!valid()">Salvar login</button></div>
  </form>`,
})
export class UserForm {
  readonly user = input<Schema['UserResponse'] | null>(null);
  readonly saved = output<void>();
  private readonly usersService = inject(UsersService);
  protected readonly task = createTask();
  protected readonly name = linkedSignal(() => this.user()?.name ?? '');
  protected readonly login = linkedSignal(() => this.user()?.login ?? '');
  protected readonly password = signal('');
  protected readonly company = signal<number | null>(null);
  protected readonly role = signal<number | null>(null);
  protected readonly valid = computed(
    () =>
      this.name().trim() !== '' &&
      this.login().trim() !== '' &&
      (this.user() !== null ||
        (this.password().length >= 8 && this.company() !== null && this.role() !== null)),
  );

  protected async save(): Promise<void> {
    const user = this.user(),
      body = { name: this.name().trim(), login: this.login().trim() };
    const ok = await this.task.run(
      () =>
        user
          ? this.usersService.update(user.id, body)
          : this.usersService.create({
              ...body,
              password: this.password(),
              companies: [{ companyId: this.company()!, roleId: this.role()! }],
            }),
      'Login salvo.',
    );
    if (ok) this.saved.emit();
  }
}

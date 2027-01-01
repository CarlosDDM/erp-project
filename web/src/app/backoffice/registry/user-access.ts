import { ChangeDetectionStrategy, Component, inject, input, output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import type { Schema } from '../../core/api/api';
import { createTask } from '../../core/task';
import { CompanySelect } from '../../shared/stores/company-select';
import { UI } from '../../ui';
import { RoleSelect } from './role-select';
import { UsersService } from './users.service';

/** Lojas, perfis e senha de um usuário já cadastrado. Cada mudança é gravada na hora. */
@Component({
  selector: 'app-user-access',
  imports: [UI, FormsModule, CompanySelect, RoleSelect],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<div class="stack">
    <h3>Lojas e perfis</h3>
    <table>
      <tbody>
        @for (c of user().companies; track c.companyId) {
          <tr>
            <td>{{ c.companyName }}</td>
            <td>
              <app-role-select
                [label]="'Perfil em ' + c.companyName"
                [value]="c.roleId"
                (valueChange)="changeRole(c.companyId, $event)"
              />
            </td>
            <td class="num">
              <button
                uiButton
                kind="quiet"
                type="button"
                [attr.aria-label]="'Tirar de ' + c.companyName"
                [disabled]="user().companies.length === 1"
                (click)="leave(c.companyId)"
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
      ><ui-field label="Perfil"><app-role-select [(value)]="role" /></ui-field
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
      ><button uiButton kind="secondary" [disabled]="password().length < 8">Trocar senha</button>
    </form>
  </div>`,
  styles: '.add { align-items: flex-start; } .add button { margin-top: 28px; }',
})
export class UserAccess {
  readonly user = input.required<Schema['UserResponse']>();
  readonly changed = output<Schema['UserResponse']>();
  private readonly usersService = inject(UsersService);
  private readonly task = createTask();
  protected readonly company = signal<number | null>(null);
  protected readonly role = signal<number | null>(null);
  protected readonly password = signal('');

  protected join(): Promise<void> {
    return this.update(
      () =>
        this.usersService.addCompany(this.user().id, {
          companyId: this.company()!,
          roleId: this.role()!,
        }),
      'Loja adicionada.',
    );
  }
  protected changeRole(companyId: number, roleId: number | null): Promise<void> {
    return this.update(
      () => this.usersService.changeRole(this.user().id, companyId, { roleId: roleId! }),
      'Perfil alterado.',
    );
  }
  protected leave(companyId: number): Promise<void> {
    return this.update(
      () => this.usersService.removeCompany(this.user().id, companyId),
      'Usuário retirado da loja.',
    );
  }
  protected changePassword(): Promise<void> {
    return this.update(
      () => this.usersService.changePassword(this.user().id, { newPassword: this.password() }),
      'Senha trocada.',
    );
  }

  private async update(action: () => Promise<unknown>, message: string): Promise<void> {
    const ok = await this.task.run(async () => {
      await action();
      this.changed.emit(await firstValueFrom(this.usersService.find(this.user().id)));
    }, message);
    if (ok) {
      this.company.set(null);
      this.role.set(null);
      this.password.set('');
    }
  }
}

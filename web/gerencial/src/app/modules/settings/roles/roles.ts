import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Schema } from '../../../core/api/api';
import { RolesService } from './roles.service';
import { createTask } from '@erp/comum/core/task';
import { Lookups } from '../../../shared/stores/lookups';
import { UI } from '@erp/comum/ui';

@Component({
  selector: 'app-roles',
  imports: [UI, FormsModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<ui-page-header title="Perfis" text="Por enquanto o perfil só identifica a função."
      ><button uiButton type="button" (click)="open(null)">Novo perfil</button></ui-page-header
    >
    <ui-load [of]="roles">
      @if (roles.data()?.length) {
        <div class="box">
          <table class="list">
            <thead>
              <tr>
                <th>Perfil</th>
                <th><span class="sr-only">Ações</span></th>
              </tr>
            </thead>
            <tbody>
              @for (r of roles.data(); track r.id) {
                <tr uiRow>
                  <th class="m-title">{{ r.type }}</th>
                  <td class="num m-value">
                    <button
                      uiButton
                      kind="quiet"
                      type="button"
                      data-open
                      [attr.aria-label]="'Renomear ' + r.type"
                      (click)="open(r)"
                    >
                      Renomear
                    </button>
                  </td>
                </tr>
              }
            </tbody>
          </table>
        </div>
      } @else {
        <ui-empty text="Nenhum perfil cadastrado." />
      }
    </ui-load>
    @if (editing()) {
      <ui-dialog
        [title]="current() ? 'Renomear perfil' : 'Novo perfil'"
        [width]="400"
        (closed)="editing.set(false)"
        ><form class="stack" (ngSubmit)="save()">
          <ui-field label="Nome do perfil"
            ><input name="type" maxlength="50" [(ngModel)]="type" /></ui-field
          ><button uiButton [busy]="task.busy()" [disabled]="!type().trim()">Salvar perfil</button>
        </form></ui-dialog
      >
    }`,
})
export class Roles {
  private readonly rolesService = inject(RolesService);
  private readonly lookups = inject(Lookups);
  protected readonly task = createTask();
  protected readonly roles = this.lookups.roles();
  protected readonly editing = signal(false);
  protected readonly current = signal<Schema['RoleResponse'] | null>(null);
  protected readonly type = signal('');
  protected open(r: Schema['RoleResponse'] | null): void {
    this.current.set(r);
    this.type.set(r?.type ?? '');
    this.editing.set(true);
  }
  protected async save(): Promise<void> {
    const id = this.current()?.id,
      body = { type: this.type().trim() };
    if (
      await this.task.run(
        () => (id ? this.rolesService.update(id, body) : this.rolesService.create(body)),
        'Perfil salvo.',
      )
    ) {
      this.editing.set(false);
      this.lookups.refresh('roles');
    }
  }
}

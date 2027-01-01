import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Api, Schema } from '../core/api/api';
import { createTask } from '../core/task';
import { Lookups } from '../shared/lookups';
import { UI } from '../ui';

@Component({
  selector: 'app-roles',
  imports: [UI, FormsModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<ui-page-header
      title="Perfis"
      text="Por enquanto o perfil só identifica a função. As permissões virão com o login."
      ><button uiButton type="button" (click)="open(null)">Novo perfil</button></ui-page-header
    >
    <ui-load [of]="roles">
      @if (roles.data()?.length) {
        <table>
          <thead>
            <tr>
              <th>Perfil</th>
              <th><span class="soft">Ações</span></th>
            </tr>
          </thead>
          <tbody>
            @for (r of roles.data(); track r.id) {
              <tr>
                <td class="strong">{{ r.type }}</td>
                <td class="num">
                  <button
                    uiButton
                    kind="quiet"
                    type="button"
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
  private readonly api = inject(Api);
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
        () =>
          id
            ? this.api.put('/api/Role/{id}', { path: { id }, body })
            : this.api.post('/api/Role', { body }),
        'Perfil salvo.',
      )
    ) {
      this.editing.set(false);
      this.lookups.refresh('roles');
    }
  }
}

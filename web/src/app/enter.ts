import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  linkedSignal,
  signal,
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { Api } from './core/api/api';
import { Session } from './core/session';
import { createTask } from './core/task';
import { Lookups } from './shared/lookups';
import { CompanySelect } from './shared/company-select';
import { UI } from './ui';

/** Escolha de loja e operador. Provisória: será trocada pelo login. */
@Component({
  selector: 'app-enter',
  imports: [UI, FormsModule, CompanySelect],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<main>
    <div class="tag">
      <i></i>
      <h1>Quem está operando?</h1>
      <p>Acesso de teste, sem senha. Não use em uma loja de verdade.</p>
    </div>
    <div class="form">
      <ui-load [of]="companies">
        @if (companies.data()?.length && users.data()?.length) {
          <form class="stack" (ngSubmit)="enter('/pdv')">
            <ui-field label="Loja"><app-company-select [(value)]="companyId" /></ui-field>
            <ui-field
              label="Operador"
              [hint]="
                operators().length
                  ? undefined
                  : 'Nenhum usuário nesta loja. Cadastre um em Usuários, na administração.'
              "
            >
              <select name="user" [(ngModel)]="userId">
                @for (u of operators(); track u.id) {
                  <option [ngValue]="u.id">{{ u.name }}</option>
                }
              </select></ui-field
            >
            <button uiButton [disabled]="!userId()">Abrir o PDV</button>
            <button
              uiButton
              kind="secondary"
              type="button"
              [disabled]="!userId()"
              (click)="enter('/admin')"
            >
              Abrir a administração
            </button>
          </form>
        } @else if (companies.data() && users.data()) {
          <form class="stack" (ngSubmit)="setup()">
            <h2>Cadastre a primeira loja</h2>
            <ui-field label="Nome da loja"
              ><input name="store" maxlength="100" [(ngModel)]="store"
            /></ui-field>
            <ui-field label="Seu nome"
              ><input name="name" maxlength="100" [(ngModel)]="name"
            /></ui-field>
            <ui-field label="Usuário"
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
    </div>
  </main>`,
  styles: `
    main {
      min-height: 100%;
      display: grid;
      grid-template-columns: minmax(0, 1.1fr) minmax(0, 1fr);
    }
    .tag {
      position: relative;
      display: grid;
      align-content: center;
      gap: 16px;
      padding: 48px 48px 48px 15%;
      background: var(--tag);
      clip-path: polygon(0 0, calc(100% - 90px) 0, 100% 50%, calc(100% - 90px) 100%, 0 100%);
    }
    .tag i {
      position: absolute;
      top: calc(50% - 15px);
      right: 44px;
      width: 30px;
      height: 30px;
      border-radius: 50%;
      background: #fff;
    }
    .tag h1 {
      font-size: clamp(40px, 5.5vw, 72px);
      max-width: 8ch;
    }
    .tag p {
      max-width: 32ch;
      font-size: 18px;
    }
    .form {
      align-self: center;
      width: min(420px, 100%);
      margin: auto;
      padding: 32px 24px;
    }
    @media (max-width: 760px) {
      main {
        grid-template-columns: 1fr;
      }
      .tag {
        padding: 32px 24px 64px;
        clip-path: polygon(0 0, 100% 0, 100% calc(100% - 36px), 50% 100%, 0 calc(100% - 36px));
      }
      .tag i {
        display: none;
      }
      .tag h1 {
        max-width: none;
      }
      .form {
        align-self: start;
      }
    }
  `,
})
export class Enter {
  private readonly api = inject(Api);
  private readonly session = inject(Session);
  private readonly router = inject(Router);
  private readonly lookups = inject(Lookups);
  protected readonly task = createTask();
  protected readonly companies = this.lookups.companies();
  protected readonly users = this.lookups.users();

  protected readonly companyId = linkedSignal<number | null>(
    () => this.session.companyId() ?? this.companies.data()?.[0]?.id ?? null,
  );
  protected readonly operators = computed(() =>
    (this.users.data() ?? []).filter((u) =>
      u.companies.some((c) => c.companyId === this.companyId()),
    ),
  );
  protected readonly userId = linkedSignal<number | null>(() => {
    const list = this.operators();
    return (list.find((u) => u.id === this.session.userId()) ?? list[0])?.id ?? null;
  });

  protected readonly store = signal('');
  protected readonly name = signal('');
  protected readonly login = signal('');
  protected readonly password = signal('');

  protected enter(url: string): void {
    const company = this.companies.data()!.find((c) => c.id === this.companyId())!;
    const user = this.operators().find((u) => u.id === this.userId())!;
    this.session.enter({
      companyId: company.id,
      companyName: company.name,
      userId: user.id,
      userName: user.name,
    });
    void this.router.navigateByUrl(url);
  }

  protected async setup(): Promise<void> {
    await this.task.run(async () => {
      // Uma tentativa anterior pode ter parado no meio: aproveita o que já foi criado.
      const company =
        this.companies.data()![0] ??
        (await this.api.post('/api/Company', {
          body: { name: this.store().trim(), type: 'Matriz' },
        }));
      this.lookups.refresh('companies');
      const roles = this.lookups.roles().data() ?? [];
      const role =
        roles.find((r) => r.type === 'Administrador') ??
        (await this.api.post('/api/Role', { body: { type: 'Administrador' } }));
      const user = await this.api.post('/api/User', {
        body: {
          name: this.name().trim(),
          login: this.login().trim(),
          password: this.password(),
          companies: [{ companyId: company.id, roleId: role.id }],
        },
      });
      this.lookups.refresh('users');
      this.lookups.refresh('roles');
      this.session.enter({
        companyId: company.id,
        companyName: company.name,
        userId: user.id,
        userName: user.name,
      });
      await this.router.navigateByUrl('/admin');
    }, 'Loja criada.');
  }
}

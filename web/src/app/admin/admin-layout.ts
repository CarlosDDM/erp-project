import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { Session } from '../core/session';

@Component({
  selector: 'app-admin-layout',
  imports: [RouterOutlet, RouterLink, RouterLinkActive],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<aside [class.open]="menu()">
      <div class="who">
        <strong>{{ session.operator()?.companyName }}</strong
        ><span>{{ session.operator()?.userName }}</span>
        <button
          type="button"
          class="toggle"
          [attr.aria-expanded]="menu()"
          (click)="menu.set(!menu())"
        >
          Menu
        </button>
      </div>
      <nav aria-label="Administração">
        @for (g of groups; track g.name) {
          <section>
            <h3>{{ g.name }}</h3>
            @for (l of g.links; track l[0]) {
              <a
                [routerLink]="'/admin' + l[0]"
                routerLinkActive="on"
                [routerLinkActiveOptions]="{ exact: l[0] === '' }"
                (click)="menu.set(false)"
                >{{ l[1] }}</a
              >
            }
          </section>
        }
        <section class="foot">
          <a routerLink="/pdv">Abrir o PDV</a
          ><button type="button" (click)="leave()">Trocar operador</button>
        </section>
      </nav>
    </aside>
    <main><router-outlet /></main>`,
  styles: `
    :host {
      display: grid;
      grid-template-columns: 232px minmax(0, 1fr);
      height: 100%;
    }
    aside {
      display: flex;
      flex-direction: column;
      background: var(--shelf);
      overflow: auto;
    }
    .who {
      display: grid;
      padding: 18px 20px;
    }
    .who strong {
      font: 700 22px/1.2 var(--display);
    }
    nav {
      display: grid;
      gap: 18px;
      padding: 0 0 20px;
    }
    h3 {
      padding: 0 20px 4px;
      font:
        600 14px Barlow,
        sans-serif;
      color: var(--soft);
    }
    nav a,
    nav button {
      display: flex;
      align-items: center;
      width: calc(100% - 10px);
      min-height: 38px;
      padding: 4px 20px;
      border: 0;
      background: none;
      color: inherit;
      font: inherit;
      font-weight: 500;
      text-align: left;
      text-decoration: none;
      cursor: pointer;
    }
    nav a:hover,
    nav button:hover {
      background: #e0e2de;
    }
    nav .on,
    nav .on:hover {
      background: var(--tag);
      font-weight: 600;
      clip-path: polygon(0 0, calc(100% - 14px) 0, 100% 50%, calc(100% - 14px) 100%, 0 100%);
    }
    .foot {
      border-top: 1px solid var(--line);
      padding-top: 12px;
    }
    .toggle {
      display: none;
    }
    main {
      padding: 28px clamp(16px, 3vw, 40px) 64px;
      overflow: auto;
    }
    @media (max-width: 820px) {
      :host {
        grid-template-columns: 1fr;
        grid-template-rows: auto 1fr;
      }
      .who {
        grid-template-columns: 1fr auto;
        padding: 10px 16px;
      }
      .who span {
        grid-row: 2;
      }
      .toggle {
        display: block;
        grid-row: 1 / 3;
        grid-column: 2;
        min-height: 44px;
        padding: 0 16px;
        border: 2px solid var(--ink);
        border-radius: 4px;
        background: none;
        font: inherit;
        font-weight: 600;
      }
      nav {
        display: none;
      }
      .open nav {
        display: grid;
        max-height: 70dvh;
        overflow: auto;
      }
    }
  `,
})
export class AdminLayout {
  private readonly router = inject(Router);
  protected readonly session = inject(Session);
  protected readonly menu = signal(false);
  protected readonly groups = [
    {
      name: 'Vendas',
      links: [
        ['', 'Resumo'],
        ['/vendas', 'Vendas'],
        ['/devolucoes', 'Devoluções'],
        ['/caixas', 'Caixas'],
        ['/relatorios', 'Relatórios'],
      ],
    },
    {
      name: 'Produtos',
      links: [
        ['/produtos', 'Produtos'],
        ['/categorias', 'Categorias'],
        ['/precos', 'Preços e markup'],
      ],
    },
    {
      name: 'Estoque',
      links: [
        ['/estoque', 'Estoque'],
        ['/compras', 'Compras'],
        ['/transferencias', 'Transferências'],
        ['/fornecedores', 'Fornecedores'],
      ],
    },
    {
      name: 'Cadastros',
      links: [
        ['/empresas', 'Lojas'],
        ['/usuarios', 'Usuários'],
        ['/perfis', 'Perfis'],
      ],
    },
  ];
  protected leave(): void {
    this.session.leave();
    void this.router.navigateByUrl('/entrar');
  }
}

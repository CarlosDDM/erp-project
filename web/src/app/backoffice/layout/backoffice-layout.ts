import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { Session } from '../../core/session';
import { Icon, IconName } from '../../ui/icon';

const groups: { name: string; links: [path: string, label: string, icon: IconName][] }[] = [
  {
    name: 'Vendas',
    links: [
      ['', 'Resumo', 'home'],
      ['/vendas', 'Vendas', 'sale'],
      ['/devolucoes', 'Devoluções', 'return'],
      ['/caixas', 'Caixas', 'register'],
      ['/relatorios', 'Relatórios', 'report'],
    ],
  },
  {
    name: 'Catálogo',
    links: [
      ['/produtos', 'Produtos', 'product'],
      ['/categorias', 'Categorias', 'category'],
      ['/precos', 'Preços e markup', 'price'],
    ],
  },
  {
    name: 'Estoque',
    links: [
      ['/estoque', 'Estoque', 'stock'],
      ['/compras', 'Compras', 'purchase'],
      ['/transferencias', 'Transferências', 'transfer'],
      ['/fornecedores', 'Fornecedores', 'supplier'],
    ],
  },
  {
    name: 'Cadastros',
    links: [
      ['/empresas', 'Lojas', 'store'],
      ['/usuarios', 'Usuários', 'user'],
      ['/perfis', 'Perfis', 'role'],
    ],
  },
];

@Component({
  selector: 'app-backoffice-layout',
  imports: [RouterOutlet, RouterLink, RouterLinkActive, Icon],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<aside [class.open]="menu()">
      <div class="who">
        <strong>{{ session.operator()?.companyName }}</strong><span>{{
          session.operator()?.userName
        }}</span>
        <button
          type="button"
          class="toggle"
          [attr.aria-expanded]="menu()"
          (click)="menu.set(!menu())"
        >
          Menu
        </button>
      </div>
      <nav aria-label="Backoffice">
        <a class="pdv" routerLink="/pdv"><ui-icon name="register" />Abrir o PDV</a>
        @for (g of groups; track g.name) {
          <section>
            <h3>{{ g.name }}</h3>
            @for (l of g.links; track l[0]) {
              <a
                [routerLink]="'/backoffice' + l[0]"
                routerLinkActive="on"
                [routerLinkActiveOptions]="{ exact: l[0] === '' }"
                (click)="menu.set(false)"
                ><ui-icon [name]="l[2]" />{{ l[1] }}</a
              >
            }
          </section>
        }
        <section>
          <button type="button" (click)="leave()"><ui-icon name="leave" />Trocar operador</button>
        </section>
      </nav>
    </aside>
    <main>
      <div><router-outlet /></div>
    </main>`,
  styles: `
    :host {
      display: grid;
      grid-template-columns: 244px minmax(0, 1fr);
      height: 100%;
    }
    aside {
      display: flex;
      flex-direction: column;
      background: var(--blue);
      color: #fff;
      overflow: auto;
    }
    aside :focus-visible {
      outline-color: var(--tag);
      outline-offset: -4px;
    }
    .who {
      display: grid;
      padding: 20px 20px 14px;
    }
    .who strong {
      font: 700 24px/1.1 var(--display);
    }
    .who span {
      color: #ccd4ff;
    }
    nav {
      display: grid;
      gap: 16px;
      padding-bottom: 20px;
    }
    h3 {
      padding: 0 20px 2px;
      font:
        500 14px Barlow,
        sans-serif;
      color: #b4bfff;
    }
    nav a,
    nav button {
      display: flex;
      align-items: center;
      gap: 12px;
      width: calc(100% - 12px);
      min-height: 40px;
      padding: 4px 20px;
      border: 0;
      background: none;
      color: inherit;
      font:
        500 16px Barlow,
        sans-serif;
      text-align: left;
      text-decoration: none;
      cursor: pointer;
    }
    nav a:hover,
    nav button:hover {
      background: var(--blue-deep);
    }
    nav .on,
    nav .on:hover {
      background: var(--tag);
      color: var(--ink);
      font-weight: 600;
      clip-path: polygon(0 0, calc(100% - 16px) 0, 100% 50%, calc(100% - 16px) 100%, 0 100%);
    }
    nav .pdv {
      width: auto;
      margin: 0 20px;
      padding: 4px 14px;
      border: 2px solid #8f9df0;
      border-radius: 4px;
    }
    .toggle {
      display: none;
    }
    main {
      background: var(--shelf);
      overflow: auto;
    }
    main > div {
      max-width: 1400px;
      padding: 28px clamp(16px, 2.6vw, 36px) 64px;
    }
    @media (max-width: 860px) {
      :host {
        grid-template-columns: 1fr;
        grid-template-rows: auto minmax(0, 1fr);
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
        padding: 0 18px;
        border: 2px solid #fff;
        border-radius: 4px;
        background: none;
        color: #fff;
        font:
          600 16px Barlow,
          sans-serif;
      }
      nav {
        display: none;
      }
      .open nav {
        display: grid;
        max-height: 75dvh;
        padding-top: 6px;
        overflow: auto;
      }
    }
  `,
})
export class BackofficeLayout {
  private readonly router = inject(Router);
  protected readonly session = inject(Session);
  protected readonly menu = signal(false);
  protected readonly groups = groups;
  protected leave(): void {
    this.session.leave();
    void this.router.navigateByUrl('/entrar');
  }
}

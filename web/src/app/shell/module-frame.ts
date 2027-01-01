import { ChangeDetectionStrategy, Component, inject, input, signal } from '@angular/core';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import type { AppModule } from '../core/modules';
import { Session } from '../core/session';
import { Icon } from '../ui/icon';

/** Moldura dos módulos administrativos: o menu mostra só as telas do módulo aberto. */
@Component({
  selector: 'app-module-frame',
  imports: [RouterOutlet, RouterLink, RouterLinkActive, Icon],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<aside [class.open]="menu()">
      <div class="who">
        <strong>{{ module().name }}</strong><span
          >{{ session.operator()?.companyName }}, {{ session.operator()?.userName }}</span
        ><button
          type="button"
          class="toggle"
          [attr.aria-expanded]="menu()"
          (click)="menu.set(!menu())"
        >
          Menu
        </button>
      </div>
      <nav [attr.aria-label]="module().name">
        @for (l of module().links; track l.path) {
          <a
            [routerLink]="l.path ? ['/', module().path, l.path] : ['/', module().path]"
            routerLinkActive="on"
            [routerLinkActiveOptions]="{ exact: l.path === '' }"
            (click)="menu.set(false)"
            ><ui-icon [name]="l.icon" />{{ l.label }}</a
          >
        }
        <div class="foot">
          <a routerLink="/inicio"><ui-icon name="category" />Todos os módulos</a
          ><button type="button" (click)="leave()"><ui-icon name="leave" />Trocar operador</button>
        </div>
      </nav>
    </aside>
    <main>
      <div><router-outlet /></div>
    </main>`,
  styles: `
    :host {
      display: grid;
      grid-template-columns: 236px minmax(0, 1fr);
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
      padding: 22px 20px 18px;
    }
    .who strong {
      font: 700 32px/1.1 var(--display);
    }
    .who span {
      color: #ccd4ff;
      font-size: 15px;
    }
    nav {
      display: flex;
      flex: 1;
      flex-direction: column;
      gap: 2px;
      padding-bottom: 14px;
    }
    nav a,
    nav button {
      display: flex;
      align-items: center;
      gap: 12px;
      width: calc(100% - 12px);
      min-height: 44px;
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
    .foot {
      margin-top: auto;
      padding-top: 12px;
      border-top: 1px solid #4a5cb8;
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
      .who strong {
        font-size: 24px;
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
        display: flex;
      }
    }
  `,
})
export class ModuleFrame {
  /** Vem dos dados da rota. */
  readonly module = input.required<AppModule>();
  private readonly router = inject(Router);
  protected readonly session = inject(Session);
  protected readonly menu = signal(false);
  protected leave(): void {
    this.session.leave();
    void this.router.navigateByUrl('/entrar');
  }
}

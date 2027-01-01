import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { Session } from '../core/session';
import { UI } from '../ui';
import { CashMovement } from './cash-movement';
import { OpenRegister } from './open-register';
import { Register } from './register';

@Component({
  selector: 'app-pdv-layout',
  imports: [UI, RouterOutlet, RouterLink, RouterLinkActive, CashMovement, OpenRegister],
  providers: [Register],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<header>
      <strong>{{ session.operator()?.companyName }}</strong
      ><span>{{ session.operator()?.userName }}</span>
      @if (register.here()) {
        <nav aria-label="Caixa">
          <a routerLink="/pdv" routerLinkActive="on" [routerLinkActiveOptions]="{ exact: true }"
            >Vender</a
          ><a routerLink="/pdv/vendas" routerLinkActive="on">Vendas</a>
          <button type="button" (click)="moving.set('supply')">Suprimento</button
          ><button type="button" (click)="moving.set('withdrawal')">Sangria</button
          ><a routerLink="/pdv/fechar" routerLinkActive="on">Fechar caixa</a>
        </nav>
      }
      <nav class="end">
        <a routerLink="/admin">Administração</a
        ><button type="button" (click)="leave()">Trocar operador</button>
      </nav>
    </header>
    <main>
      <ui-load [of]="register.state">
        @if (register.here()) {
          <router-outlet />
        } @else {
          <app-open-register />
        }
      </ui-load>
    </main>
    @if (moving(); as kind) {
      @if (register.here(); as s) {
        <ui-dialog
          [title]="kind === 'supply' ? 'Suprimento' : 'Sangria'"
          [width]="420"
          (closed)="moving.set(null)"
          ><app-cash-movement [sessionId]="s.id" [kind]="kind" (saved)="moving.set(null)"
        /></ui-dialog>
      }
    }`,
  styles: `
    :host {
      display: grid;
      grid-template-rows: auto minmax(0, 1fr);
      height: 100%;
    }
    header {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      gap: 4px 16px;
      padding: 0 24px;
      background: var(--ink);
      color: #fff;
    }
    strong {
      font: 700 22px var(--display);
    }
    nav {
      display: flex;
      flex-wrap: wrap;
    }
    .end {
      margin-left: auto;
    }
    nav a,
    nav button {
      display: inline-flex;
      align-items: center;
      min-height: 52px;
      padding: 0 14px;
      border: 0;
      background: none;
      color: #fff;
      font: inherit;
      font-weight: 500;
      text-decoration: none;
      cursor: pointer;
    }
    nav a:hover,
    nav button:hover {
      background: #3a372e;
    }
    nav .on,
    nav .on:hover {
      background: #fff;
      color: var(--ink);
    }
    header :focus-visible {
      outline-color: var(--tag);
      outline-offset: -4px;
    }
    main {
      overflow: auto;
    }
    main > ui-load {
      height: 100%;
    }
    @media (max-width: 820px) {
      header {
        padding: 6px 0 0;
      }
      strong {
        padding-left: 16px;
      }
      nav {
        flex: 1 0 100%;
        flex-wrap: nowrap;
        overflow-x: auto;
        margin: 0;
      }
      nav a,
      nav button {
        flex: none;
        min-height: 44px;
      }
    }
  `,
})
export class PdvLayout {
  private readonly router = inject(Router);
  protected readonly session = inject(Session);
  protected readonly register = inject(Register);
  protected readonly moving = signal<'supply' | 'withdrawal' | null>(null);
  protected leave(): void {
    this.session.leave();
    void this.router.navigateByUrl('/entrar');
  }
}

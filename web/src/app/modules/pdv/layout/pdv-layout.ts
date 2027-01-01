import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { Session } from '../../../core/session';
import { UI } from '../../../ui';
import { CashMovement } from '../components/cash-movement';
import { OpenRegister } from '../components/open-register';
import { Register } from '../services/register.store';

@Component({
  selector: 'app-pdv-layout',
  imports: [UI, RouterOutlet, RouterLink, RouterLinkActive, CashMovement, OpenRegister],
  providers: [Register],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<header>
      <div class="who">
        <strong>{{ session.operator()?.companyName }}</strong><span>{{
          session.operator()?.userName
        }}</span>
      </div>
      @if (register.here()) {
        <nav aria-label="Caixa">
          <a routerLink="/pdv" routerLinkActive="on" [routerLinkActiveOptions]="{ exact: true }"
            ><ui-icon name="sale" />Vender</a
          ><a routerLink="/pdv/vendas" routerLinkActive="on"><ui-icon name="report" />Vendas</a>
          <button type="button" (click)="moving.set('supply')">
            <ui-icon name="add" />Suprimento</button
          ><button type="button" (click)="moving.set('withdrawal')">
            <ui-icon name="remove" />Sangria</button
          ><a routerLink="/pdv/fechar" routerLinkActive="on"
            ><ui-icon name="register" />Fechar caixa</a
          >
        </nav>
      }
      <nav class="end">
        <a routerLink="/inicio"><ui-icon name="category" />Módulos</a
        ><button type="button" (click)="leave()"><ui-icon name="leave" />Trocar operador</button>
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
      align-items: stretch;
      gap: 20px;
      padding: 0 24px;
      background: var(--blue);
      color: #fff;
    }
    .who {
      display: grid;
      align-content: center;
      padding: 6px 0;
      line-height: 1.2;
    }
    strong {
      font: 700 21px/1.1 var(--display);
    }
    .who span {
      font-size: 14px;
      color: #ccd4ff;
    }
    nav {
      display: flex;
    }
    .end {
      margin-left: auto;
    }
    nav a,
    nav button {
      display: inline-flex;
      align-items: center;
      gap: 8px;
      min-height: 58px;
      padding: 0 12px;
      border: 0;
      background: none;
      color: #fff;
      font:
        500 16px Barlow,
        sans-serif;
      text-decoration: none;
      white-space: nowrap;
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
    }
    header :focus-visible {
      outline-color: var(--tag);
      outline-offset: -4px;
    }
    main {
      overflow: auto;
      background: var(--shelf);
    }
    main > ui-load {
      height: 100%;
    }
    @media (max-width: 1180px) {
      .end a,
      .end button {
        font-size: 0;
        gap: 0;
      }
      .end ui-icon {
        font-size: 18px;
      }
    }
    @media (max-width: 900px) {
      header {
        flex-wrap: wrap;
        gap: 0;
        padding: 4px 0 0;
      }
      .who {
        flex: 1;
        padding-left: 16px;
      }
      nav:not(.end) {
        order: 3;
        flex: 1 0 100%;
        overflow-x: auto;
      }
      nav a,
      nav button {
        flex: none;
        min-height: 48px;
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

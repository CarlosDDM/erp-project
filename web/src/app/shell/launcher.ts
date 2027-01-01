import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { Router } from '@angular/router';
import { Session } from '../core/session';
import { UI } from '../ui';
import { ModuleTile } from './module-tile';
import { AvailableModules } from './modules';

/** Os módulos do sistema como produtos em uma prateleira. Mostra só os que a pessoa pode abrir. */
@Component({
  selector: 'app-launcher',
  imports: [UI, ModuleTile],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<header>
      <div>
        <strong>{{ session.operator()?.companyName }}</strong><span>{{
          session.operator()?.userName
        }}</span>
      </div>
      <button type="button" (click)="leave()"><ui-icon name="leave" />Trocar operador</button>
    </header>
    <main>
      <h1>O que você vai fazer?</h1>
      @if (modules.list().length) {
        <nav aria-label="Módulos">
          @for (m of modules.list(); track m.id) {
            <app-module-tile [module]="m" />
          }
        </nav>
      } @else {
        <ui-empty
          text="Seu usuário ainda não tem acesso a nenhum módulo. Peça a liberação ao administrador da loja."
        />
      }
    </main>`,
  styles: `
    :host {
      display: grid;
      grid-template-rows: auto 1fr;
      height: 100%;
      background: var(--shelf);
      overflow: auto;
    }
    header {
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: 16px;
      padding: 10px max(5vw, 20px);
      background: var(--blue);
      color: #fff;
    }
    header div {
      display: grid;
      line-height: 1.2;
    }
    strong {
      font: 700 22px/1.1 var(--display);
    }
    header div span {
      color: #ccd4ff;
    }
    button {
      display: inline-flex;
      align-items: center;
      gap: 8px;
      min-height: 48px;
      border: 0;
      background: none;
      color: #fff;
      font:
        500 16px Barlow,
        sans-serif;
      cursor: pointer;
    }
    button:hover {
      text-decoration: underline;
    }
    header :focus-visible {
      outline-color: var(--tag);
    }
    main {
      align-self: center;
      width: min(1240px, 100%);
      margin: 0 auto;
      padding: 28px max(3vw, 20px) 48px;
    }
    h1 {
      margin: 0 24px 18px;
      font-size: clamp(36px, 4.6vw, 54px);
    }
    nav {
      display: grid;
      grid-template-columns: repeat(3, 1fr);
      row-gap: 22px;
    }
    @media (max-width: 820px) {
      main {
        align-self: start;
        padding-inline: 12px;
      }
      h1 {
        margin-inline: 8px;
      }
      nav {
        grid-template-columns: 1fr 1fr;
      }
    }
  `,
})
export class Launcher {
  private readonly router = inject(Router);
  protected readonly session = inject(Session);
  protected readonly modules = inject(AvailableModules);
  protected leave(): void {
    this.session.leave();
    void this.router.navigateByUrl('/entrar');
  }
}

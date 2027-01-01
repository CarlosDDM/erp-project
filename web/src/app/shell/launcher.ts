import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { Router } from '@angular/router';
import { Session } from '../core/session';
import { UI } from '../ui';
import { ModuleTile } from './module-tile';
import { AvailableModules } from './modules';

/** Tela de módulos: um bloco clicável para cada um que a pessoa pode abrir. */
@Component({
  selector: 'app-launcher',
  imports: [UI, ModuleTile],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<header>
      <span class="mark"><ui-icon name="store" /></span>
      <strong>{{ session.operator()?.companyName }}</strong>
      <span class="soft who">{{ session.operator()?.userName }}</span>
      <button type="button" (click)="leave()">Trocar operador</button>
    </header>
    <main>
      <h1>Módulos</h1>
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
      grid-template-columns: minmax(0, 1fr);
      height: 100%;
      overflow: auto;
      background: var(--bg);
    }
    header {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      gap: 8px 16px;
      min-height: 60px;
      padding: 0 24px;
      border-bottom: 1px solid var(--line);
      background: var(--surface);
    }
    .mark {
      display: grid;
      place-items: center;
      width: 32px;
      height: 32px;
      border-radius: 6px;
      background: var(--action);
      color: #fff;
    }
    strong {
      font-size: 17px;
      font-weight: 600;
    }
    .who {
      margin-left: auto;
    }
    button {
      min-height: 44px;
      padding: 0;
      border: 0;
      background: none;
      color: var(--action);
      font: 500 15px var(--sans);
      cursor: pointer;
    }
    main {
      width: min(1160px, 100%);
      margin: 0 auto;
      padding: 40px 24px;
    }
    h1 {
      margin-bottom: 20px;
    }
    nav {
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(min(100%, 300px), 1fr));
      gap: 16px;
    }
    @media (max-width: 600px) {
      header {
        gap: 0 10px;
        padding: 0 16px;
      }
      .who {
        display: none;
      }
      button {
        margin-left: auto;
      }
      main {
        padding: 20px 16px;
      }
      nav {
        gap: 10px;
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

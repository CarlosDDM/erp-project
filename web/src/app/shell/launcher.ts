import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { Session } from '../core/session';
import { UI } from '../ui';
import { AvailableModules } from './modules';

/** Os módulos do sistema como produtos em uma prateleira. Mostra só os que a pessoa pode abrir. */
@Component({
  selector: 'app-launcher',
  imports: [UI, RouterLink],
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
            <a [routerLink]="'/' + m.path"
              ><span class="box" [style.background]="m.color"
                ><ui-icon [name]="m.icon" /><span>{{ m.description }}</span></span
              ><span class="rail"
                ><b>{{ m.name }}</b></span
              ></a
            >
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
      width: min(1180px, 100%);
      margin: 0 auto;
      padding: 32px max(3vw, 20px) 64px;
    }
    h1 {
      margin-bottom: 20px;
      font-size: clamp(38px, 5vw, 58px);
    }
    nav {
      display: grid;
      grid-template-columns: repeat(3, 1fr);
      row-gap: 28px;
    }
    a {
      display: grid;
      align-items: end;
      text-decoration: none;
    }
    .box {
      display: grid;
      align-content: center;
      justify-items: center;
      gap: 10px;
      height: 190px;
      margin: 0 26px;
      padding: 16px 20px;
      border-radius: 6px 6px 0 0;
      text-align: center;
      font-weight: 500;
      line-height: 1.3;
      transition: transform 0.14s;
    }
    .box ui-icon {
      font-size: 50px;
      color: var(--blue);
    }
    a:hover .box,
    a:focus-visible .box {
      transform: translateY(-8px);
    }
    .rail {
      display: block;
      height: 54px;
      text-align: center;
      background: linear-gradient(var(--steel) 0 12px, transparent 12px);
    }
    b {
      display: inline-block;
      padding: 7px 24px 6px;
      background: var(--tag);
      font: 700 30px/1.1 var(--display);
    }
    @media (max-width: 820px) {
      main {
        align-self: start;
      }
      nav {
        grid-template-columns: 1fr 1fr;
      }
      .box {
        height: 164px;
        margin: 0 10px;
        padding: 12px;
        font-size: 15px;
      }
      .box ui-icon {
        font-size: 40px;
      }
      b {
        padding: 6px 14px 5px;
        font-size: 24px;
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

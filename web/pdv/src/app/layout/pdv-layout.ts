import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { filter, map, skip } from 'rxjs';
import { Session } from '@erp/comum/core/session';
import { UI } from '@erp/comum/ui';
import { CashMovement } from '../components/cash-movement';
import { OpenRegister } from '../components/open-register';
import { CashWrites } from '../services/cash-writes.store';
import { Register } from '../services/register.store';

@Component({
  selector: 'app-pdv-layout',
  imports: [UI, RouterOutlet, RouterLink, RouterLinkActive, CashMovement, OpenRegister],
  providers: [Register, CashWrites],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<header>
      <a class="who" routerLink="/">Caixa de {{ session.operator()?.userName }}</a>
      @if (register.ready()) {
        <nav aria-label="Caixa">
          @if (away()) {
            <a routerLink="/">Voltar à venda</a>
          }
          <a routerLink="/vendas" routerLinkActive="on" ariaCurrentWhenActive="page">Histórico</a>
          <button type="button" (click)="moving.set('supply')">Suprimento</button>
          <button type="button" (click)="moving.set('withdrawal')">Sangria</button>
          @if (register.here()) {
            <a routerLink="/fechar" routerLinkActive="on" ariaCurrentWhenActive="page"
              >Fechar caixa</a
            >
          }
        </nav>
      }
      <div class="end">
        <span class="soft">{{ session.operator()?.companyName }}</span>
        <button type="button" (click)="leave()">Sair do PDV</button>
      </div>
    </header>
    <main>
      <h1 class="sr-only">PDV</h1>
      <ui-load [of]="register.state">
        @if (register.ready()) {
          <router-outlet />
        } @else {
          <app-open-register />
        }
      </ui-load>
    </main>
    @if (moving(); as kind) {
      @if (register.ready()) {
        <ui-dialog
          [title]="kind === 'supply' ? 'Suprimento' : 'Sangria'"
          [width]="420"
          (closed)="moving.set(null)"
          ><app-cash-movement
            [sessionId]="register.here()?.id ?? null"
            [kind]="kind"
            (saved)="saved()"
        /></ui-dialog>
      }
    }`,
  styles: `
    :host {
      display: grid;
      grid-template-rows: auto minmax(0, 1fr);
      grid-template-columns: minmax(0, 1fr);
      height: 100%;
      background: var(--bg);
    }
    header {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      gap: 0 8px;
      min-height: 60px;
      padding: 0 24px;
      background: var(--surface);
      border-bottom: 1px solid var(--line);
    }
    nav,
    .end {
      display: flex;
      align-items: center;
    }
    .end {
      gap: 8px;
      margin-left: auto;
    }
    header a,
    header button {
      display: inline-flex;
      align-items: center;
      min-height: 44px;
      padding: 0 12px;
      border: 0;
      border-radius: 6px;
      background: none;
      color: var(--ink);
      font: 500 15px var(--sans);
      white-space: nowrap;
      cursor: pointer;
    }
    header a:hover,
    header button:hover {
      background: var(--bg);
    }
    header .who {
      margin-right: 8px;
      padding: 0;
      font-size: 17px;
      font-weight: 600;
    }
    header .on {
      color: var(--action);
      background: var(--tint);
    }
    main {
      overflow: auto;
    }
    main > ui-load {
      height: 100%;
    }
    @media (max-width: 900px) {
      header {
        padding: 0 12px;
      }
      nav > * {
        flex: none;
      }
      nav a,
      nav button {
        padding: 0 8px;
      }
      nav {
        order: 3;
        flex: 1 0 100%;
        flex-wrap: wrap;
        padding: 3px 0;
      }
      .end .soft {
        display: none;
      }
    }
  `,
})
export class PdvLayout {
  private readonly router = inject(Router);
  protected readonly session = inject(Session);
  protected readonly register = inject(Register);
  protected readonly moving = signal<'supply' | 'withdrawal' | null>(null);
  private readonly url = toSignal(
    this.router.events.pipe(
      filter((e) => e instanceof NavigationEnd),
      map((e) => e.urlAfterRedirects),
    ),
    { initialValue: this.router.url },
  );
  /** Fora da tela de venda, aparece o caminho de volta. */
  protected readonly away = computed(() => !/^\/(\?.*)?$/.test(this.url()));

  constructor() {
    // Uma venda ou um cancelamento pode ter aberto o caixa: ao mudar de tela, relê.
    this.router.events
      .pipe(
        filter((e) => e instanceof NavigationEnd),
        // A primeira é a navegação que criou esta moldura: o caixa já está sendo lido.
        skip(1),
        takeUntilDestroyed(),
      )
      .subscribe(() => this.register.state.reload());
  }

  protected saved(): void {
    this.moving.set(null);
    this.register.state.reload();
  }

  /** Volta à entrada do PDV: a venda em andamento e o que falta conferir ficam no nome de quem sai. */
  protected leave(): void {
    this.session.leave();
    void this.router.navigateByUrl('/entrar');
  }
}

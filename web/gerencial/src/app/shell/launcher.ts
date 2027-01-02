import { NgTemplateOutlet } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { Access } from '@erp/comum/core/access';
import { formatMoney } from '@erp/comum/core/format';
import { load } from '@erp/comum/core/load';
import { mediaQuery } from '@erp/comum/core/media';
import { Session } from '@erp/comum/core/session';
import { OpenRegisters } from '../shared/sales/open-registers';
import { Stat } from '@erp/comum/ui/stat';
import { HomeTodos } from './home-todos';
import { HomeService } from './home.service';
import { UI } from '@erp/comum/ui';
import { ModuleTile } from './module-tile';
import { AvailableModules } from './modules';

/**
 * Tela inicial: como a loja está hoje, o que há para resolver e um bloco clicável para cada módulo que a
 * pessoa pode abrir.
 */
@Component({
  selector: 'app-launcher',
  imports: [UI, Stat, RouterLink, NgTemplateOutlet, ModuleTile, HomeTodos, OpenRegisters],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<header>
      <span class="mark"><ui-icon name="store" /></span>
      <strong>{{ session.operator()?.companyName }}</strong>
      <span class="soft who">{{ session.operator()?.userName }}</span>
      @for (m of top(); track m.id) {
        <a class="settings" [routerLink]="'/' + m.path"
          ><ui-icon [name]="m.icon" /><span>{{ m.name }}</span></a
        >
      }
      <button type="button" (click)="leave()">Trocar operador</button>
    </header>
    <main>
      <h1>Início</h1>
      @if (modules.list().length) {
        <div class="top">
          <ui-load class="side" [of]="progress">
            @if (progress.data(); as p) {
              @if (p.starting) {
                <ui-panel title="Primeiros passos" class="steps">
                  <ol>
                    <li>
                      <span [class.done]="p.hasProducts">Cadastre o primeiro produto</span>
                      @if (p.hasProducts) {
                        <small class="soft">Feito</small>
                      } @else if (access.can('catalog')) {
                        <a routerLink="/catalogo/produtos/novo">Cadastrar produto</a>
                      }
                    </li>
                    <li>
                      <span [class.done]="p.hasStock">Dê entrada no estoque da loja</span>
                      @if (p.hasStock) {
                        <small class="soft">Feito</small>
                      } @else if (access.can('stock')) {
                        <a routerLink="/estoque/entradas/nova">Lançar nota de compra</a>
                      }
                    </li>
                    <li>
                      <span>Venda no PDV</span>
                      <small class="soft">Abra o endereço do PDV no caixa</small>
                    </li>
                  </ol>
                </ui-panel>
              } @else if (showsSales()) {
                <ui-panel box class="sold">
                  <ui-load [of]="sold">
                    @if (sold.data(); as s) {
                      <ui-stat
                        big
                        label="Vendido hoje"
                        [value]="s.count ? money(s.revenue) : 'Nada ainda'"
                        [note]="s.count === 1 ? '1 venda' : s.count ? s.count + ' vendas' : ''"
                      />
                    }
                  </ui-load>
                  @if (access.can('sales')) {
                    <a routerLink="/vendas">Ver vendas</a>
                  }
                </ui-panel>
                @if (!narrow()) {
                  <ng-container [ngTemplateOutlet]="registers" />
                }
              }
            }
          </ui-load>
          @if (!narrow()) {
            <app-home-todos [modules]="modules.list()" />
          }
        </div>
        <h2>Módulos</h2>
        <nav aria-label="Módulos">
          @for (m of tiles(); track m.id) {
            <app-module-tile [module]="m" />
          }
        </nav>
        <!-- No celular os módulos vêm logo depois do vendido; o resto fica abaixo deles. -->
        @if (narrow()) {
          <div class="below">
            <app-home-todos [modules]="modules.list()" [limit]="3" />
            @if (progress.data() && !progress.data()!.starting && showsSales()) {
              <ng-container [ngTemplateOutlet]="registers" />
            }
          </div>
        }
        <ng-template #registers>
          <ui-panel title="Caixas abertos">
            <app-open-registers [companyId]="session.current.companyId" [limit]="4" />
            @if (access.can('sales')) {
              <a class="more" routerLink="/vendas/caixas">Ver caixas</a>
            }
          </ui-panel>
        </ng-template>
      } @else {
        <ui-empty
          text="Seu usuário ainda não tem acesso a nenhum módulo. Peça a liberação ao administrador da loja."
        />
      }
    </main>`,
  styles: `
    :host {
      display: flex;
      flex-direction: column;
      height: 100%;
      overflow: auto;
      background: var(--bg);
    }
    header {
      flex: none;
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
    .settings {
      display: inline-flex;
      align-items: center;
      gap: 6px;
      min-height: 44px;
      font-weight: 500;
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
      width: min(1760px, 100%);
      margin: 0 auto;
      padding: 24px 32px 40px;
    }
    h1 {
      margin-bottom: 16px;
    }
    h2 {
      margin: 28px 0 12px;
    }
    .top {
      display: flex;
      flex-wrap: wrap;
      align-items: stretch;
      gap: 16px;
    }
    /* Em tela larga os blocos dos números entram direto na fileira; em menor, empilham ao lado da lista. */
    .top > .side {
      display: contents;
    }
    .sold {
      flex: 1 1 240px;
      display: flex;
      flex-direction: column;
      align-items: flex-start;
      gap: 8px;
    }
    .top ui-panel[title] {
      flex: 1 1 280px;
    }
    .top ui-panel.steps {
      flex: 1 1 420px;
    }
    app-home-todos {
      flex: 4 1 420px;
    }
    @media (max-width: 1599px) {
      .top > .side {
        display: flex;
        flex: 1 1 300px;
        flex-direction: column;
        gap: 16px;
      }
      .side > ui-panel,
      .top .side ui-panel[title] {
        flex: none;
      }
      app-home-todos {
        flex: 2 1 420px;
      }
    }
    .below {
      display: grid;
      gap: 16px;
      margin-top: 24px;
    }
    .top a,
    .below a.more {
      display: inline-flex;
      align-items: center;
      min-height: 44px;
      font-weight: 500;
    }
    ol {
      margin: 0;
      padding-left: 20px;
    }
    ol li {
      padding: 4px 0;
    }
    ol li span {
      display: block;
      font-weight: 500;
    }
    .done {
      color: var(--soft);
      text-decoration: line-through;
    }
    nav {
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(min(100%, 240px), 1fr));
      gap: 12px;
    }
    @media (max-width: 600px) {
      header {
        gap: 0 10px;
        padding: 0 16px;
      }
      .who {
        display: none;
      }
      header strong {
        flex: 1 1 0;
        overflow: hidden;
        text-overflow: ellipsis;
        white-space: nowrap;
      }
      /* No celular o botão fica só com o ícone; o nome continua para a leitura de tela. */
      .settings {
        justify-content: center;
        min-width: 44px;
        font-size: 18px;
      }
      .settings span {
        position: absolute;
        width: 1px;
        height: 1px;
        overflow: hidden;
        clip-path: inset(50%);
      }
      main {
        padding: 16px 12px 32px;
      }
      nav {
        gap: 10px;
      }
      h2 {
        margin-top: 20px;
      }
    }
  `,
})
export class Launcher {
  private readonly router = inject(Router);
  protected readonly session = inject(Session);
  protected readonly modules = inject(AvailableModules);
  protected readonly access = inject(Access);
  private readonly home = inject(HomeService);
  protected readonly money = formatMoney;
  protected readonly narrow = mediaQuery('(max-width: 600px)');
  protected readonly tiles = computed(() => this.modules.list().filter((m) => !m.top));
  protected readonly top = computed(() => this.modules.list().filter((m) => m.top));
  protected readonly showsSales = computed(
    () => this.access.can('sales') || this.access.can('management'),
  );
  protected readonly progress = load(
    () => (this.modules.list().length ? this.session.companyId() : undefined),
    (companyId) => this.home.progress(companyId),
  );
  protected readonly sold = load(
    () => (this.showsSales() ? this.session.companyId() : undefined),
    (companyId) => this.home.soldToday(companyId),
  );
  protected leave(): void {
    this.session.leave();
    void this.router.navigateByUrl('/entrar');
  }
}

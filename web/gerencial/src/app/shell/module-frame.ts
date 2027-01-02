import { NgTemplateOutlet } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  effect,
  inject,
  input,
  signal,
  viewChild,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { mediaQuery } from '@erp/comum/core/media';
import type { AppModule } from '@erp/comum/core/modules';
import { PageTitle } from '@erp/comum/core/page-title';
import { Session } from '@erp/comum/core/session';
import { Icon } from '@erp/comum/ui/icon';

/**
 * Moldura dos módulos administrativos: o menu mostra só as telas do módulo aberto e o caminho de volta.
 * No celular o menu abre por botão, em uma janela que prende o foco e fecha com Esc.
 */
@Component({
  selector: 'app-module-frame',
  imports: [NgTemplateOutlet, RouterOutlet, RouterLink, RouterLinkActive, Icon],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<ng-template #menu>
      <a class="back" routerLink="/inicio"><ui-icon name="back" />Todos os módulos</a>
      <p class="name"><ui-icon [name]="module().icon" />{{ module().name }}</p>
      <nav [attr.aria-label]="module().name">
        <ul>
          @for (l of module().links; track l.path) {
            <li>
              <a
                class="link"
                [routerLink]="l.path ? ['/', module().path, l.path] : ['/', module().path]"
                routerLinkActive="on"
                ariaCurrentWhenActive="page"
                [routerLinkActiveOptions]="
                  l.path === ''
                    ? {
                        paths: 'exact',
                        queryParams: 'ignored',
                        matrixParams: 'ignored',
                        fragment: 'ignored',
                      }
                    : { exact: false }
                "
                (click)="open.set(false)"
                >{{ l.label }}</a
              >
            </li>
          }
        </ul>
      </nav>
      <div class="foot">
        <strong>{{ session.operator()?.userName }}</strong>
        <span class="soft">{{ session.operator()?.companyName }}</span>
      </div>
    </ng-template>

    @if (narrow()) {
      <header class="bar">
        <button
          type="button"
          class="burger"
          aria-label="Menu"
          aria-haspopup="dialog"
          [attr.aria-expanded]="open()"
          (click)="open.set(true)"
        >
          <ui-icon name="menu" />
        </button>
        <span aria-hidden="true">{{ title.text() || module().name }}</span>
      </header>
      <dialog
        #drawer
        class="side"
        aria-label="Menu"
        (close)="open.set(false)"
        (click)="backdrop($event)"
        (keydown)="trap($event)"
      >
        @if (open()) {
          <ng-container *ngTemplateOutlet="menu" />
        }
      </dialog>
    } @else {
      <aside class="side"><ng-container *ngTemplateOutlet="menu" /></aside>
    }
    <main>
      <div><router-outlet /></div>
    </main>`,
  styles: `
    :host {
      display: grid;
      grid-template-columns: 220px minmax(0, 1fr);
      grid-template-rows: minmax(0, 1fr);
      height: 100%;
    }
    .side {
      display: flex;
      flex-direction: column;
      gap: 4px;
      padding: 16px 12px;
      background: var(--bg);
      overflow: auto;
    }
    aside {
      border-right: 1px solid var(--line);
    }
    ul {
      display: grid;
      gap: 4px;
      margin: 0;
      padding: 0;
      list-style: none;
    }
    .back,
    .link {
      display: flex;
      flex: none;
      align-items: center;
      gap: 10px;
      min-height: 40px;
      padding: 0 10px;
      border-radius: 6px;
      color: #3b4454;
      font-weight: 500;
    }
    .back {
      margin-bottom: 12px;
    }
    .name {
      display: flex;
      align-items: center;
      gap: 10px;
      padding: 0 10px 12px;
      font-size: 19px;
      font-weight: 600;
    }
    .name ui-icon {
      color: var(--action);
    }
    .back:hover,
    .link:hover {
      background: var(--neutral);
    }
    .link.on {
      background: var(--tint);
      color: var(--action);
      font-weight: 600;
    }
    .foot {
      display: grid;
      margin-top: auto;
      padding: 16px 10px 4px;
    }
    .foot strong {
      font-weight: 500;
    }
    .foot span {
      font-size: 14px;
    }
    main {
      overflow: auto;
    }
    main > div {
      max-width: 1320px;
      padding: 28px 32px 48px;
    }
    .bar {
      display: flex;
      align-items: center;
      gap: 6px;
      min-height: 56px;
      padding: 0 8px;
      border-bottom: 1px solid var(--line);
      font-size: 20px;
      font-weight: 600;
    }
    .burger {
      display: grid;
      place-items: center;
      width: 44px;
      height: 44px;
      border: 0;
      border-radius: 6px;
      background: none;
      color: inherit;
      font-size: 18px;
      cursor: pointer;
    }
    dialog {
      width: min(280px, 86vw);
      max-width: none;
      height: 100%;
      max-height: none;
      margin: 0;
      border: 0;
    }
    dialog:not([open]) {
      display: none;
    }
    dialog::backdrop {
      background: rgb(27 33 48 / 0.5);
    }
    @media (max-width: 860px) {
      :host {
        grid-template-columns: 1fr;
        grid-template-rows: auto minmax(0, 1fr);
      }
      main > div {
        padding: 12px 16px 40px;
      }
      .back,
      .link {
        min-height: 44px;
      }
    }
  `,
})
export class ModuleFrame {
  /** Vem dos dados da rota. */
  readonly module = input.required<AppModule>();
  private readonly router = inject(Router);
  protected readonly session = inject(Session);
  protected readonly title = inject(PageTitle);
  protected readonly narrow = mediaQuery('(max-width: 860px)');
  protected readonly open = signal(false);
  private readonly drawer = viewChild<ElementRef<HTMLDialogElement>>('drawer');

  constructor() {
    effect(() => {
      const drawer = this.drawer()?.nativeElement;
      const open = this.open();
      if (!drawer || drawer.open === open) return;
      if (open) drawer.showModal();
      else drawer.close();
    });
    // Trocar de tela fecha o menu.
    this.router.events.pipe(takeUntilDestroyed()).subscribe(() => this.open.set(false));
  }

  protected backdrop(event: MouseEvent): void {
    if (event.target === event.currentTarget) this.open.set(false);
  }

  /** O Tab dá a volta dentro do menu em vez de ir para a barra do navegador. */
  protected trap(event: KeyboardEvent): void {
    if (event.key !== 'Tab') return;
    const items = [...this.drawer()!.nativeElement.querySelectorAll<HTMLElement>('a, button')];
    const edge = event.shiftKey ? items[0] : items.at(-1);
    if (document.activeElement !== edge) return;
    event.preventDefault();
    (event.shiftKey ? items.at(-1) : items[0])?.focus();
  }
}

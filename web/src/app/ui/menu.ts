import { ChangeDetectionStrategy, Component, ElementRef, input, viewChild } from '@angular/core';

let next = 1;

/**
 * Ações raras de uma linha, atrás do "⋯". Os itens vão dentro, como botões ou links com role="menuitem".
 * Setas andam entre eles; Esc e clique fora fecham.
 */
@Component({
  selector: 'ui-menu',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<button
      #toggle
      type="button"
      class="toggle"
      aria-haspopup="menu"
      [attr.aria-label]="label()"
      [attr.popovertarget]="id"
    >
      <span aria-hidden="true">⋯</span>
    </button>
    <div
      #list
      popover="auto"
      role="menu"
      [id]="id"
      [attr.aria-label]="label()"
      (toggle)="opened($event)"
      (click)="close()"
      (keydown)="key($event)"
    >
      <ng-content />
    </div>`,
  styles: `
    :host {
      display: inline-block;
    }
    .toggle {
      display: inline-grid;
      place-items: center;
      width: 36px;
      height: 36px;
      border: 0;
      border-radius: 6px;
      background: none;
      color: var(--soft);
      font: 700 20px/1 var(--sans);
      cursor: pointer;
    }
    .toggle:hover {
      background: var(--neutral);
    }
    [popover] {
      position: fixed;
      inset: auto;
      min-width: 190px;
      margin: 0;
      padding: 4px;
      border: 1px solid var(--line);
      border-radius: 8px;
      background: var(--surface);
      box-shadow: 0 8px 24px rgb(27 33 48 / 0.16);
    }
    :host ::ng-deep [role='menuitem'] {
      display: flex;
      align-items: center;
      width: 100%;
      min-height: 40px;
      padding: 0 12px;
      border: 0;
      border-radius: 4px;
      background: none;
      color: var(--ink);
      font: 500 15px var(--sans);
      text-align: left;
      cursor: pointer;
    }
    :host ::ng-deep [role='menuitem']:hover {
      background: var(--bg);
    }
    :host ::ng-deep [role='menuitem'].bad {
      color: var(--red);
    }
    @media (pointer: coarse), (max-width: 600px) {
      .toggle {
        width: 44px;
        height: 44px;
      }
      :host ::ng-deep [role='menuitem'] {
        min-height: 44px;
      }
    }
  `,
})
export class Menu {
  readonly label = input.required<string>();
  protected readonly id = `menu-${next++}`;
  private readonly toggle = viewChild.required<ElementRef<HTMLButtonElement>>('toggle');
  private readonly list = viewChild.required<ElementRef<HTMLElement>>('list');

  protected opened(event: Event): void {
    if ((event as ToggleEvent).newState !== 'open') return;
    const list = this.list().nativeElement;
    const box = this.toggle().nativeElement.getBoundingClientRect();
    const below = box.bottom + 4 + list.offsetHeight <= innerHeight;
    list.style.top = `${below ? box.bottom + 4 : box.top - 4 - list.offsetHeight}px`;
    list.style.left = `${Math.max(8, box.right - list.offsetWidth)}px`;
    this.items()[0]?.focus();
  }

  protected close(): void {
    const list = this.list().nativeElement;
    if (list.matches(':popover-open')) list.hidePopover();
  }

  protected key(event: KeyboardEvent): void {
    const step = { ArrowDown: 1, ArrowUp: -1 }[event.key];
    if (!step) return;
    event.preventDefault();
    const items = this.items();
    const index = items.indexOf(document.activeElement as HTMLElement);
    items[(index + step + items.length) % items.length]?.focus();
  }

  private items(): HTMLElement[] {
    return [...this.list().nativeElement.querySelectorAll<HTMLElement>('[role="menuitem"]')];
  }
}

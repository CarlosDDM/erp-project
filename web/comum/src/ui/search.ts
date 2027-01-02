import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  inject,
  input,
  model,
} from '@angular/core';
import { Icon } from './icon';

/** Busca igual em todas as telas: enquanto digita, com uma pequena espera, e na hora com Enter. */
@Component({
  selector: 'ui-search',
  imports: [Icon],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<ui-icon name="search" /><input
      type="search"
      maxlength="100"
      autocomplete="off"
      [attr.aria-label]="label()"
      [placeholder]="placeholder()"
      [value]="value()"
      (input)="type($event)"
      (keydown.enter)="now($event)"
    />`,
  styles: `
    :host {
      display: flex;
      flex: 1 1 280px;
      align-items: center;
      gap: 8px;
      max-width: 420px;
      height: 40px;
      padding: 0 12px;
      border: 1px solid var(--control);
      border-radius: 6px;
      color: var(--soft);
    }
    :host(:focus-within) {
      outline: 3px solid var(--action);
      outline-offset: 2px;
    }
    input:not(#_) {
      flex: 1;
      height: 100%;
      padding: 0;
      border: 0;
      outline: 0;
    }
    @media (pointer: coarse), (max-width: 600px) {
      :host {
        height: 44px;
        flex-basis: 100%;
        max-width: none;
      }
    }
  `,
})
export class Search {
  readonly value = model('');
  readonly label = input('Buscar');
  readonly placeholder = input('Buscar');
  private timer?: ReturnType<typeof setTimeout>;

  constructor() {
    inject(DestroyRef).onDestroy(() => clearTimeout(this.timer));
  }

  protected type(event: Event): void {
    const text = (event.target as HTMLInputElement).value.trim();
    clearTimeout(this.timer);
    this.timer = setTimeout(() => this.value.set(text), 300);
  }

  protected now(event: Event): void {
    event.preventDefault();
    clearTimeout(this.timer);
    this.value.set((event.target as HTMLInputElement).value.trim());
  }
}

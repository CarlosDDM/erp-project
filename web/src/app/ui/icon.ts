import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import type { IconName } from '../core/icon-name';

/** Traços em uma grade de 24, todos com a mesma espessura. */
const paths: Record<IconName, string> = {
  sales: 'M3 4h2l2.5 11h10L20 7H6M9 20h.01M17 20h.01',
  catalog: 'M12 3l8 4.5v9L12 21l-8-4.5v-9zM4 7.5l8 4.5 8-4.5M12 12v9',
  stock: 'M3 20V9l9-5 9 5v11M7 20v-8h10v8M7 16h10',
  management: 'M4 20h16M7 20v-7M12 20V5M17 20v-10',
  registry:
    'M9 11a3.5 3.5 0 1 0 0-7 3.5 3.5 0 0 0 0 7M3 20c0-3.5 2.7-6 6-6s6 2.5 6 6M16 4.5a3.5 3.5 0 0 1 0 6.5M18 14.5c1.9.9 3 2.9 3 5.5',
  integrations: 'M4 12h11M11 7l5 5-5 5M16 4h4v16h-4',
  register: 'M4 13h16v7H4zM7 13V7h10v6M9 4h6M8 16.5h8',
  store: 'M4 10v10h16V10M3 10l2-6h14l2 6a3 3 0 0 1-6 0 3 3 0 0 1-6 0 3 3 0 0 1-6 0',
  search: 'M11 18a7 7 0 1 0 0-14 7 7 0 0 0 0 14M16 16l5 5',
  lock: 'M6 11h12v9H6zM8.5 11V8a3.5 3.5 0 0 1 7 0v3',
  back: 'M15 6l-6 6 6 6',
  menu: 'M4 7h16M4 12h16M4 17h16',
  barcode: 'M4 6v12M8 6v12M11 6v12M15 6v12M18 6v12M20.5 6v12',
  add: 'M12 5v14M5 12h14',
  remove: 'M5 12h14',
};

/** Sempre ao lado de um texto ou de um botão com nome, por isso fica fora da leitura de tela. */
@Component({
  selector: 'ui-icon',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<svg viewBox="0 0 24 24" aria-hidden="true"><path [attr.d]="d()" /></svg>`,
  styles: `
    :host {
      display: inline-flex;
      flex: none;
    }
    svg {
      width: 1.33em;
      height: 1.33em;
      fill: none;
      stroke: currentColor;
      stroke-width: 1.8;
      stroke-linecap: round;
      stroke-linejoin: round;
    }
  `,
})
export class Icon {
  readonly name = input.required<IconName>();
  protected readonly d = computed(() => paths[this.name()]);
}

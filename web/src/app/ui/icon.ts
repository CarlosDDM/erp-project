import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import type { IconName } from '../core/icon-name';

/** Traços em uma grade de 24, todos com a mesma espessura. */
const paths: Record<IconName, string> = {
  home: 'M3 11 12 4l9 7M6 9.5V20h12V9.5M10 20v-6h4v6',
  sale: 'M4 5h2l2.2 10.5h10L20.5 8H7M9.5 20h.01M17 20h.01',
  return: 'M9 7 4 12l5 5M4 12h11a5 5 0 0 1 0 10h-2',
  register: 'M4 11h16v9H4zM7 11V5h7v6M17 11V8M8 15h8',
  report: 'M4 20h16M7 20v-7M12 20V6M17 20v-10',
  product: 'M4 8l8-4 8 4v9l-8 4-8-4zM4 8l8 4 8-4M12 12v9',
  category: 'M4 5h7v6H4zM13 13h7v6h-7zM7.500 11v5H13',
  price: 'M10 4h10v10l-9 8-9-9zM15.500 8.500h.01',
  stock: 'M3 20V9l9-5 9 5v11M7 20v-8h10v8M7 16h10',
  purchase: 'M3 7h11v10H3zM14 10h4l3 3v4h-7M7 19.500h.01M17 19.500h.01',
  transfer: 'M4 8h14l-3-3M20 16H6l3 3',
  supplier: 'M4 20V9l6 4V9l6 4V5h4v15zM8 17h.01M12 17h.01M16 17h.01',
  store: 'M4 10v10h16V10M3 10l2-6h14l2 6zM10 20v-6h4v6',
  user: 'M12 12a4 4 0 1 0 0-8 4 4 0 0 0 0 8zM4 21c0-4 3.500-6 8-6s8 2 8 6',
  role: 'M8 15a4 4 0 1 0 0-8 4 4 0 0 0 0 8zM12 11h9M18 11v4',
  leave: 'M14 4H5v16h9M10 12h11M17 8l4 4-4 4',
  barcode: 'M4 6v12M7 6v12M10.500 6v12M13 6v12M17 6v12M20 6v12',
  add: 'M12 5v14M5 12h14',
  remove: 'M5 12h14',
  close: 'M6 6l12 12M18 6 6 18',
  money: 'M3 7h18v10H3zM12 14.500a2.500 2.500 0 1 0 0-5 2.500 2.500 0 0 0 0 5z',
  pause: 'M9 6v12M15 6v12',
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
      width: 1.4em;
      height: 1.4em;
      fill: none;
      stroke: currentColor;
      stroke-width: 2;
      stroke-linecap: round;
      stroke-linejoin: round;
    }
  `,
})
export class Icon {
  readonly name = input.required<IconName>();
  protected readonly d = computed(() => paths[this.name()]);
}

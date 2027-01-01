import { ChangeDetectionStrategy, Component, inject, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Access } from '../../core/access';
import { FORMATS } from '../../core/format';
import { Session } from '../../core/session';
import { UI } from '../../ui';

/** Preço atual, sem custo nem margem: quem cadastra produtos pode não ter acesso a eles. */
@Component({
  selector: 'app-product-price',
  imports: [UI, FORMATS, RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<ui-panel [title]="'Preço em ' + session.current.companyName">
    @if (price() !== null) {
      <p class="tag">{{ price() | money }}</p>
    } @else {
      <p class="soft">Ainda sem preço: o PDV não consegue vendê-lo.</p>
    }
    @if (access.can('management')) {
      <a uiButton kind="secondary" routerLink="/gestao/precos">Mudar na Gestão</a>
    } @else {
      <p class="soft">O preço é definido por quem tem acesso à Gestão.</p>
    }
  </ui-panel>`,
  styles:
    '.tag { display: table; margin-bottom: 16px; padding: 6px 18px 6px 40px; background: var(--tag); font: 700 40px/1 var(--display); clip-path: polygon(22px 0, 100% 0, 100% 100%, 22px 100%, 0 50%); } p.soft { margin-bottom: 12px; }',
})
export class ProductPrice {
  readonly price = input.required<number | null>();
  protected readonly session = inject(Session);
  protected readonly access = inject(Access);
}

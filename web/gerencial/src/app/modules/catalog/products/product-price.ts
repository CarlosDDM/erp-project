import { ChangeDetectionStrategy, Component, inject, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Access } from '@erp/comum/core/access';
import { FORMATS } from '@erp/comum/core/format';
import { Session } from '@erp/comum/core/session';
import { UI } from '@erp/comum/ui';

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
    '.tag { margin-bottom: 16px; font-size: 32px; font-weight: 600; } p.soft { margin-bottom: 12px; }',
})
export class ProductPrice {
  readonly price = input.required<number | null>();
  protected readonly session = inject(Session);
  protected readonly access = inject(Access);
}

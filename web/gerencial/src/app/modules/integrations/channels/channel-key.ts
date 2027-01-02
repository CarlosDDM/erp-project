import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { Button } from '@erp/comum/ui/button';
import { CopyField } from './copy-field';

/** A chave do canal, visível só agora. */
@Component({
  selector: 'app-channel-key',
  imports: [Button, CopyField],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<div class="stack">
    <p>
      Guarde esta chave no serviço que vai enviar os pedidos.
      <strong>Ela não aparece de novo.</strong>
      Se perder, troque a chave.
    </p>
    <app-copy-field label="Chave do canal" [value]="apiKey()" />
    <p class="soft">
      A loja virtual WooCommerce não usa a chave: ela usa o endereço e o segredo do webhook.
    </p>
    <div class="row end">
      <button uiButton type="button" (click)="done.emit()">Já guardei a chave</button>
    </div>
  </div>`,
})
export class ChannelKey {
  readonly apiKey = input.required<string>();
  readonly done = output<void>();
}

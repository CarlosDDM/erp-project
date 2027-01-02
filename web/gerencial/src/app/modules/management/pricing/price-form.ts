import {
  ChangeDetectionStrategy,
  Component,
  inject,
  input,
  linkedSignal,
  output,
  signal,
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import { PricingService } from './pricing.service';
import { FORMATS } from '@erp/comum/core/format';
import { Session } from '@erp/comum/core/session';
import { createTask } from '@erp/comum/core/task';
import { UI } from '@erp/comum/ui';

/** Novo preço, para a rede toda ou só para a loja do operador. Vale o preço mais recente. */
@Component({
  selector: 'app-price-form',
  imports: [UI, FORMATS, FormsModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<form class="stack" (ngSubmit)="save()">
    <ui-field label="Novo preço"><ui-money testId="novo-preco" [(value)]="price" /></ui-field>
    @if (recommended()) {
      <p class="soft">
        Recomendado: {{ recommended() | money }}
        <button uiButton kind="quiet" type="button" (click)="price.set(recommended()!)">
          Usar este valor
        </button>
      </p>
    }
    <div>
      <label class="check"
        ><input type="radio" name="scope" [value]="false" [(ngModel)]="onlyHere" /> Todas as
        lojas</label
      ><br /><label class="check"
        ><input type="radio" name="scope" [value]="true" [(ngModel)]="onlyHere" /> Só
        {{ session.current.companyName }}</label
      >
    </div>
    <button uiButton [busy]="task.busy()" [disabled]="!price()">Salvar preço</button>
  </form>`,
})
export class PriceForm {
  readonly productId = input.required<number>();
  readonly current = input<number | null>();
  readonly recommended = input<number | null>();
  readonly saved = output<void>();
  private readonly pricingService = inject(PricingService);
  protected readonly session = inject(Session);
  protected readonly task = createTask();
  protected readonly price = linkedSignal<number | null>(() => this.current() ?? null);
  protected readonly onlyHere = signal(false);

  protected async save(): Promise<void> {
    const body = {
      productId: this.productId(),
      price: this.price()!,
      companyId: this.onlyHere() ? this.session.current.companyId : null,
    };
    if (await this.task.run(() => this.pricingService.setPrice(body), 'Preço salvo.'))
      this.saved.emit();
  }
}

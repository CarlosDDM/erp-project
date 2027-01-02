import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
  linkedSignal,
  output,
} from '@angular/core';
import type { Schema } from '../../../core/api/api';
import { createTask } from '@erp/comum/core/task';
import { UI } from '@erp/comum/ui';
import { PricingService } from './pricing.service';

/** Markup só deste produto, no lugar do que ele herda da categoria. */
@Component({
  selector: 'app-product-markup-form',
  imports: [UI],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<form class="stack" (submit)="$event.preventDefault(); save()">
    <ui-field label="Markup próprio (%)" hint="Vazio herda da categoria."
      ><ui-number [decimals]="2" testId="markup" [(value)]="markup"
    /></ui-field>
    <button uiButton kind="secondary" [busy]="task.busy()" [disabled]="markup() === own()">
      Salvar markup
    </button>
  </form>`,
})
export class ProductMarkupForm {
  readonly product = input.required<Schema['PricingResponse']>();
  readonly saved = output<void>();
  private readonly pricingService = inject(PricingService);
  protected readonly task = createTask();
  protected readonly own = computed(() =>
    this.product().targetMarkupSource === 'Product' ? this.product().targetMarkupPercent : null,
  );
  protected readonly markup = linkedSignal<number | null>(() => this.own());

  protected async save(): Promise<void> {
    if (
      await this.task.run(
        () => this.pricingService.setProductMarkup(this.product().productId, this.markup()),
        'Markup salvo.',
      )
    )
      this.saved.emit();
  }
}

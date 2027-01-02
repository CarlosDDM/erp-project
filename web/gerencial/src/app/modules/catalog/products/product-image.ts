import { ChangeDetectionStrategy, Component, inject, input, output } from '@angular/core';
import type { Schema } from '../../../core/api/api';
import { createTask } from '@erp/comum/core/task';
import { UI } from '@erp/comum/ui';
import { ProductThumb } from './product-thumb';
import { ProductsService } from './products.service';

@Component({
  selector: 'app-product-image',
  imports: [UI, ProductThumb],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<ui-panel title="Imagem"
    ><div class="row">
      @if (product().imageUrl) {
        <ui-product-thumb [image]="product().imageUrl" />
      } @else {
        <span class="soft">Sem foto</span>
      }
      <ui-field label="Enviar imagem" hint="Aparece no PDV."
        ><input type="file" accept="image/*" [disabled]="task.busy()" (change)="upload($event)"
      /></ui-field></div
  ></ui-panel>`,
  styles:
    'ui-product-thumb { width: 104px; height: 104px; } .row { gap: 20px; } input { max-width: 100%; }',
})
export class ProductImage {
  readonly product = input.required<Schema['ProductResponse']>();
  readonly changed = output<void>();
  private readonly productsService = inject(ProductsService);
  protected readonly task = createTask();

  protected async upload(event: Event): Promise<void> {
    const field = event.target as HTMLInputElement;
    const file = field.files?.[0];
    if (
      file &&
      (await this.task.run(
        () => this.productsService.uploadImage(this.product().id, file),
        'Imagem enviada.',
      ))
    )
      this.changed.emit();
    field.value = '';
  }
}

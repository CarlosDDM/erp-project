import { ChangeDetectionStrategy, Component, computed, inject, input, model } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { flatten } from './category-tree';
import { Lookups } from '../stores/lookups';

@Component({
  selector: 'app-category-select',
  imports: [FormsModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<select [attr.aria-label]="label()" [(ngModel)]="value">
    <option [ngValue]="null">{{ empty() }}</option>
    @for (c of categories(); track c.id) {
      <option [ngValue]="c.id">{{ c.path }}</option>
    }
  </select>`,
  styles: ':host { display: block; }',
})
export class CategorySelect {
  readonly value = model<number | null>(null);
  readonly empty = input('Todas as categorias');
  readonly label = input<string>();
  private readonly tree = inject(Lookups).categories();
  protected readonly categories = computed(() => flatten(this.tree.data() ?? []));
}

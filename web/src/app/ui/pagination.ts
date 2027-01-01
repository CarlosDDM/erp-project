import { ChangeDetectionStrategy, Component, computed, input, model } from '@angular/core';
import { Button } from './button';

@Component({
  selector: 'ui-pagination',
  imports: [Button],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `@if (total() > size()) {
    <nav aria-label="Páginas">
      <span class="soft">{{ first() }} a {{ last() }} de {{ total() }}</span>
      <button
        uiButton
        kind="secondary"
        type="button"
        [disabled]="page() === 1"
        (click)="page.set(page() - 1)"
      >
        Anterior
      </button>
      <button
        uiButton
        kind="secondary"
        type="button"
        [disabled]="last() === total()"
        (click)="page.set(page() + 1)"
      >
        Próxima
      </button>
    </nav>
  }`,
  styles: `
    nav {
      display: flex;
      align-items: center;
      justify-content: flex-end;
      gap: 12px;
      margin-top: 16px;
    }
  `,
})
export class Pagination {
  readonly total = input.required<number>();
  readonly size = input.required<number>();
  readonly page = model.required<number>();
  protected readonly first = computed(() => (this.page() - 1) * this.size() + 1);
  protected readonly last = computed(() => Math.min(this.page() * this.size(), this.total()));
}

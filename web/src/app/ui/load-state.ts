import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { Loader, messageOf } from '../core/load';
import { Button } from './button';

/** Carregando, erro com nova tentativa ou o conteúdo. */
@Component({
  selector: 'ui-load',
  imports: [Button],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: ` @if (of().error(); as error) {
      <div class="error" role="alert">
        <p>{{ message() }}</p>
        <button uiButton kind="secondary" type="button" (click)="of().reload()">
          Tentar de novo
        </button>
      </div>
    } @else if (of().data() === undefined) {
      <p class="soft" role="status">Carregando…</p>
    } @else {
      <ng-content />
    }`,
  styles: `
    :host {
      display: block;
    }
    .error {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      gap: 16px;
      padding: 16px;
      border: 1px solid var(--red);
      border-radius: 8px;
      background: var(--red-tint);
    }
  `,
})
export class LoadState {
  readonly of = input.required<Loader<unknown>>();
  protected readonly message = computed(() => messageOf(this.of().error()));
}

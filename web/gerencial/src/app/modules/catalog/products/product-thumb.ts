import { ChangeDetectionStrategy, Component, computed, input, linkedSignal } from '@angular/core';

/** A foto do produto. Sem foto não mostra nada: o nome ao lado já diz o que é. */
@Component({
  selector: 'ui-product-thumb',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `@if (shown()) {
    <img [src]="image()" alt="" loading="lazy" (error)="broken.set(true)" />
  }`,
  host: { '[class.none]': '!shown()' },
  styles: `
    :host {
      display: grid;
      place-items: center;
      width: 40px;
      height: 40px;
      overflow: hidden;
      border-radius: 4px;
      background: #fff;
      flex: none;
    }
    :host(.none) {
      display: none;
    }
    img {
      width: 100%;
      height: 100%;
      object-fit: contain;
    }
  `,
})
export class ProductThumb {
  readonly image = input<string | null>();
  protected readonly broken = linkedSignal(() => {
    this.image();
    return false;
  });
  protected readonly shown = computed(() => !!this.image() && !this.broken());
}

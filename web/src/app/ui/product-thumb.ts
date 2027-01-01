import { ChangeDetectionStrategy, Component, computed, input, linkedSignal } from '@angular/core';

const tints = ['#ffe98a', '#c9d3ff', '#ffc9c4', '#c5e8cf', '#ffdcb0', '#dcd3f5'];

/** Imagem do produto ou, sem ela, as iniciais sobre uma cor que é sempre a mesma para o mesmo nome. */
@Component({
  selector: 'ui-product-thumb',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `@if (image() && !broken()) {
      <img [src]="image()" alt="" loading="lazy" (error)="broken.set(true)" />
    } @else {
      <span aria-hidden="true">{{ initials() }}</span>
    }`,
  host: { '[style.background]': 'image() && !broken() ? "#fff" : tint()' },
  styles: `
    :host {
      display: grid;
      place-items: center;
      width: 44px;
      height: 44px;
      overflow: hidden;
      border-radius: 4px;
      container-type: size;
    }
    img {
      width: 100%;
      height: 100%;
      object-fit: contain;
    }
    span {
      font: 700 46cqh/1 var(--display);
      color: rgb(23 26 43 / 0.72);
    }
  `,
})
export class ProductThumb {
  readonly name = input.required<string>();
  readonly image = input<string | null>();
  protected readonly broken = linkedSignal(() => {
    this.image();
    return false;
  });
  protected readonly initials = computed(() => {
    const words = this.name()
      .split(/\s+/)
      .filter((w) => /^\p{L}{2,}/u.test(w));
    return (words.length > 1 ? words[0][0] + words[1][0] : this.name().slice(0, 2)).toUpperCase();
  });
  protected readonly tint = computed(
    () => tints[[...this.name()].reduce((sum, c) => sum + c.charCodeAt(0), 0) % tints.length],
  );
}

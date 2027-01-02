import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  afterNextRender,
  effect,
  input,
  output,
  viewChild,
} from '@angular/core';

/** Janela sobre a tela. O conteúdo só existe enquanto está aberta, então os campos começam limpos. */
@Component({
  selector: 'ui-dialog',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<dialog
    #box
    [attr.aria-label]="title()"
    [style.width.px]="width()"
    (cancel)="$event.preventDefault(); closed.emit()"
  >
    <header>
      <h2>{{ title() }}</h2>
      <button type="button" class="x" aria-label="Fechar janela" (click)="closed.emit()">×</button>
    </header>
    <div><ng-content /></div>
  </dialog>`,
  styles: `
    :host {
      display: contents;
    }
    dialog {
      max-width: calc(100vw - 24px);
      max-height: calc(100dvh - 24px);
      padding: 0;
      border: 0;
      border-radius: 10px;
      color: inherit;
    }
    dialog::backdrop {
      background: rgb(27 33 48 / 0.5);
    }
    header {
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: 16px;
      padding: 14px 20px 0;
    }
    div {
      padding: 14px 20px 20px;
    }
    .x {
      flex: none;
      width: 44px;
      height: 44px;
      margin-right: -12px;
      border: 0;
      border-radius: 6px;
      background: none;
      color: var(--soft);
      font-size: 26px;
      line-height: 1;
      cursor: pointer;
    }
  `,
})
export class Dialog {
  readonly title = input.required<string>();
  readonly width = input(520);
  readonly closed = output<void>();
  private readonly box = viewChild.required<ElementRef<HTMLDialogElement>>('box');

  constructor() {
    effect((cleanup) => {
      const box = this.box().nativeElement;
      box.showModal();
      cleanup(() => box.close());
    });

    // Depois do conteúdo desenhado: foca o que a tela marcou ou o primeiro campo, e não o de fechar.
    afterNextRender(() => {
      const box = this.box().nativeElement;
      (
        box.querySelector<HTMLElement>('[data-autofocus]') ??
        box.querySelector<HTMLElement>('div input, div select, div textarea, div button')
      )?.focus();
    });
  }
}

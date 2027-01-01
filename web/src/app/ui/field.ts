import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  afterNextRender,
  inject,
  input,
  signal,
} from '@angular/core';

let next = 1;

/** Rótulo, campo e ajuda. O campo vai dentro; o rótulo se liga ao primeiro controle encontrado. */
@Component({
  selector: 'ui-field',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<label [attr.for]="controlId()">{{ label() }}</label
    ><ng-content />
    @if (hint()) {
      <small>{{ hint() }}</small>
    }`,
  styles: `
    :host {
      display: block;
    }
    label {
      display: block;
      margin-bottom: 4px;
      font-weight: 600;
    }
    small {
      display: block;
      margin-top: 4px;
      font-size: 14px;
      color: var(--soft);
    }
  `,
})
export class Field {
  readonly label = input.required<string>();
  readonly hint = input<string>();
  protected readonly controlId = signal<string | null>(null);

  constructor() {
    const host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

    afterNextRender(() => {
      const control = host.querySelector('input, select, textarea');
      if (!control) return;
      control.id ||= `campo-${next++}`;
      this.controlId.set(control.id);
    });
  }
}

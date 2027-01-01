import { ChangeDetectionStrategy, Component, input, model } from '@angular/core';

export interface Tab {
  id: string;
  label: string;
}

@Component({
  selector: 'ui-tabs',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<div role="tablist">
    @for (t of tabs(); track t.id) {
      <button
        type="button"
        role="tab"
        [attr.aria-selected]="t.id === active()"
        (click)="active.set(t.id)"
      >
        {{ t.label }}
      </button>
    }
  </div>`,
  styles: `
    :host {
      display: block;
      margin-bottom: 20px;
    }
    div {
      display: flex;
      gap: 4px;
      overflow-x: auto;
      border-bottom: 2px solid var(--blue);
    }
    button {
      flex: none;
      min-height: 44px;
      padding: 8px 16px;
      border: 0;
      border-radius: 4px 4px 0 0;
      background: none;
      font: inherit;
      font-weight: 600;
      cursor: pointer;
    }
    button:hover {
      background: var(--shelf);
    }
    [aria-selected='true'],
    [aria-selected='true']:hover {
      background: var(--blue);
      color: #fff;
    }
  `,
})
export class Tabs {
  readonly tabs = input.required<Tab[]>();
  readonly active = model.required<string>();
}

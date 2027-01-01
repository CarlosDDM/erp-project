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
      margin-bottom: 16px;
    }
    div {
      display: flex;
      gap: 4px;
      overflow-x: auto;
      border-bottom: 1px solid var(--line);
    }
    button {
      flex: none;
      min-height: 44px;
      padding: 0 14px;
      border: 0;
      border-bottom: 3px solid transparent;
      background: none;
      color: var(--soft);
      font: 500 15px var(--sans);
      cursor: pointer;
    }
    button:hover {
      color: var(--ink);
    }
    button:focus-visible {
      outline-offset: -3px;
    }
    [aria-selected='true'] {
      border-bottom-color: var(--action);
      color: var(--action);
      font-weight: 600;
    }
  `,
})
export class Tabs {
  readonly tabs = input.required<Tab[]>();
  readonly active = model.required<string>();
}

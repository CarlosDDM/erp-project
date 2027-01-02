import { ChangeDetectionStrategy, Component, ElementRef, effect, inject } from '@angular/core';
import { Toasts } from '../core/toasts';

@Component({
  selector: 'ui-toasts',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `@for (t of toasts.items(); track t.id) {
    <div [class]="t.kind" [attr.role]="t.kind === 'error' ? 'alert' : 'status'">
      <span>{{ t.text }}</span>
      <button type="button" aria-label="Fechar aviso" (click)="toasts.close(t.id)">×</button>
    </div>
  }`,
  host: { popover: 'manual' },
  styles: `
    :host {
      inset: auto 16px 16px auto;
      width: min(420px, calc(100vw - 32px));
      margin: 0;
      padding: 0;
      border: 0;
      background: none;
      overflow: visible;
    }
    div {
      display: flex;
      align-items: center;
      gap: 12px;
      margin-top: 8px;
      padding: 6px 6px 6px 16px;
      border-radius: 8px;
      background: var(--ink);
      color: #fff;
      font-weight: 500;
    }
    .error {
      background: var(--red);
    }
    span {
      flex: 1;
    }
    button {
      width: 40px;
      height: 40px;
      border: 0;
      background: none;
      color: inherit;
      font-size: 22px;
      cursor: pointer;
    }
  `,
})
export class ToastList {
  protected readonly toasts = inject(Toasts);

  constructor() {
    const host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

    // Reabrir o popover leva o aviso para cima de qualquer janela aberta.
    effect(() => {
      const any = this.toasts.items().length > 0;
      if (host.matches(':popover-open')) host.hidePopover();
      if (any) host.showPopover();
    });
  }
}

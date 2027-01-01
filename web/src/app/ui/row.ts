import { Directive } from '@angular/core';

/** A linha inteira abre o registro. O teclado usa o link com `data-open` no nome. */
@Directive({
  selector: 'tr[uiRow]',
  host: { '(click)': 'open($event)', uirow: '' },
})
export class Row {
  protected open(event: Event): void {
    const target = event.target as HTMLElement;
    // Quem já tem ação própria não abre a linha; selecionar texto também não.
    if (target.closest('a, button, input, select, label, [popover]')) return;
    if (globalThis.getSelection?.()?.toString()) return;
    (event.currentTarget as HTMLElement).querySelector<HTMLElement>('[data-open]')?.click();
  }
}

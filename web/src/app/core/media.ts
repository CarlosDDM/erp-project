import { DestroyRef, Signal, inject, signal } from '@angular/core';

/** Se a consulta de mídia vale agora. Use em contexto de injeção. */
export function mediaQuery(query: string): Signal<boolean> {
  const match = globalThis.matchMedia?.(query);
  const state = signal(match?.matches ?? false);
  const update = () => state.set(match.matches);
  match?.addEventListener('change', update);
  inject(DestroyRef).onDestroy(() => match?.removeEventListener('change', update));
  return state.asReadonly();
}

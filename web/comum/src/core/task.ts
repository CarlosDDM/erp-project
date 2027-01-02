import { inject, signal } from '@angular/core';
import { messageOf } from './load';
import { Toasts } from './toasts';

/** Executa uma gravação por vez, mostra o resultado e evita clique duplo. Devolve se deu certo. */
export function createTask() {
  const toasts = inject(Toasts);
  const busy = signal(false);

  const run = async (action: () => Promise<unknown>, success?: string): Promise<boolean> => {
    if (busy()) return false;
    busy.set(true);

    try {
      await action();
      if (success) toasts.ok(success);
      return true;
    } catch (error) {
      toasts.error(messageOf(error));
      return false;
    } finally {
      busy.set(false);
    }
  };

  return { busy: busy.asReadonly(), run };
}

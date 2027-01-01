import { Signal, computed, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router } from '@angular/router';

/**
 * O registro aberto em janela fica no endereço (?venda=12): o nome na lista é um link de verdade,
 * abre em outra aba e o botão voltar fecha a janela.
 */
export function openParam(name: string): { id: Signal<number | null>; close: () => void } {
  const route = inject(ActivatedRoute);
  const router = inject(Router);
  const params = toSignal(route.queryParamMap, { requireSync: true });
  return {
    id: computed(() => Number(params().get(name)) || null),
    close: () =>
      void router.navigate([], {
        relativeTo: route,
        queryParams: { [name]: null },
        queryParamsHandling: 'merge',
      }),
  };
}

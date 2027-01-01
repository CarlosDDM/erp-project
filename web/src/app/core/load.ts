import { Signal, linkedSignal, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { Observable } from 'rxjs';
import { ApiError } from './api/api';

export interface Loader<T> {
  /** Último valor recebido; continua disponível enquanto uma nova busca acontece. */
  data: Signal<T | undefined>;
  error: Signal<Error | undefined>;
  loading: Signal<boolean>;
  reload(): void;
}

/** Busca sempre que os parâmetros mudam. Parâmetro indefinido adia a busca. Use em contexto de injeção. */
export function load<P, T>(
  params: () => P | undefined,
  fetch: (params: P) => Observable<T>,
): Loader<T> {
  // O reload() do próprio resource é ignorado durante uma busca, e uma gravação feita nesse momento
  // deixaria a tela desatualizada. Mudar a versão cancela a busca em andamento e começa outra.
  const version = signal(0);
  const source = rxResource<T, { value: P; version: number } | undefined>({
    params: () => {
      const value = params();
      const current = version();
      return value === undefined ? undefined : { value, version: current };
    },
    stream: ({ params: request }) => fetch(request!.value),
  });

  return {
    data: linkedSignal<T | undefined, T | undefined>({
      source: () => (source.hasValue() ? (source.value() as T) : undefined),
      // Nulo é uma resposta válida, como "nenhum caixa aberto"; só indefinido significa que ainda não chegou.
      computation: (value, previous) => (value === undefined ? previous?.value : value),
    }),
    error: source.error,
    loading: source.isLoading,
    reload: () => version.update((v) => v + 1),
  };
}

export const messageOf = (error: unknown): string =>
  error instanceof ApiError ? error.text : 'Ocorreu um erro inesperado. Tente de novo.';

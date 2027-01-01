import { Observable, from, map, mergeMap, of, switchMap, toArray } from 'rxjs';

/** O máximo que a API entrega em uma página. */
export const PAGE_SIZE = 100;
/** Páginas pedidas ao mesmo tempo, para uma lista grande não ocupar o servidor. */
const PARALLEL = 4;

interface Page<T> {
  items: T[];
  totalCount: number;
}

/**
 * A lista inteira de um cadastro pequeno, página por página e na ordem da API. Para o que cresce sem limite,
 * use busca digitada em vez disto.
 */
export function allPages<T extends object>(
  fetch: (page: number) => Observable<Page<T>>,
): Observable<T[]> {
  return fetch(1).pipe(
    switchMap((first) => {
      const pages = Math.ceil(first.totalCount / PAGE_SIZE);
      if (pages <= 1) return of(first.items);

      return from(Array.from({ length: pages - 1 }, (_, i) => i + 2)).pipe(
        mergeMap((page) => fetch(page).pipe(map((p) => ({ page, items: p.items }))), PARALLEL),
        toArray(),
        map((rest) => {
          const all = first.items.concat(
            ...rest.sort((a, b) => a.page - b.page).map((p) => p.items),
          );
          // Um cadastro gravado no meio da carga empurra um registro para a página seguinte.
          const seen = new Set<unknown>();
          return all.filter((item) => {
            const key = 'id' in item ? item.id : item;
            return seen.size < seen.add(key).size;
          });
        }),
      );
    }),
  );
}

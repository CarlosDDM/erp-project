import { inject } from '@angular/core';
import { forkJoin, map } from 'rxjs';
import type { Todo } from '@erp/comum/core/modules';
import { Session } from '@erp/comum/core/session';
import { RANK, blockedTodos } from '../../shared/todo/rules';
import { TodoQueries } from '../../shared/todo/todo-queries.service';
import status from './module-status.service';

export default () => {
  const { companyId } = inject(Session).current;
  return forkJoin([status(), inject(TodoQueries).blockedForSale()]).pipe(
    map(([noPrice, blocked]): Todo[] => [
      ...(noPrice
        ? [
            {
              rank: RANK.noPrice,
              title: `${noPrice.count} ${noPrice.label}`,
              note: 'Sem preço, o PDV não vende',
              action: { label: 'Ver produtos', link: ['/catalogo/produtos'] },
            },
          ]
        : []),
      ...blockedTodos(blocked.items, companyId, true),
    ]),
  );
};

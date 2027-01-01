import { inject } from '@angular/core';
import { map } from 'rxjs';
import { Session } from '../../core/session';
import { emptyTodos } from '../../shared/todo/rules';
import { TodoQueries } from '../../shared/todo/todo-queries.service';

export default () => {
  const { companyId, companyName } = inject(Session).current;
  return inject(TodoQueries)
    .outOfStock(companyId)
    .pipe(map(({ items }) => emptyTodos(items, companyName, true)));
};

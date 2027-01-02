import { inject } from '@angular/core';
import { map } from 'rxjs';
import { Session } from '@erp/comum/core/session';
import { belowTodos, lossTodos } from '../../shared/todo/rules';
import { TodoQueries } from '../../shared/todo/todo-queries.service';

export default () =>
  inject(TodoQueries)
    .pricesBelowRecommended(inject(Session).current.companyId)
    .pipe(map((below) => [...lossTodos(below), ...belowTodos(below)]));

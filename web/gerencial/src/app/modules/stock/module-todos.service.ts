import { inject } from '@angular/core';
import { forkJoin, map } from 'rxjs';
import { Api, Schema } from '../../core/api/api';
import type { Todo } from '@erp/comum/core/modules';
import { Session } from '@erp/comum/core/session';
import { RANK, emptyTodos } from '../../shared/todo/rules';
import { TodoQueries } from '../../shared/todo/todo-queries.service';

const name = (n: Schema['ReceiptListResponse']) =>
  n.number ? `Nota ${n.number}` : 'Entrada sem número';

const note = (n: Schema['ReceiptListResponse'], title: string, label: string): Todo => ({
  rank: RANK.receipt,
  title: `${name(n)} ${title}`,
  note: n.supplierName,
  action: { label, link: ['/estoque/entradas', String(n.id)] },
});

export default () => {
  const api = inject(Api);
  const { companyId, companyName } = inject(Session).current;
  const notes = (Status: 'Divergent' | 'Counted' | 'AwaitingCount') =>
    api.get('/api/Receipt', { query: { CompanyId: companyId, Status, PageSize: 3 } });

  return forkJoin({
    divergent: notes('Divergent'),
    counted: notes('Counted'),
    awaiting: notes('AwaitingCount'),
    empty: inject(TodoQueries).outOfStock(companyId),
  }).pipe(
    map(({ divergent, counted, awaiting, empty }) => [
      ...divergent.items.map((n) => note(n, 'com divergência', 'Resolver')),
      ...counted.items.map((n) => note(n, 'conferida, falta concluir', 'Concluir')),
      ...awaiting.items.map((n) => note(n, 'aguardando conferência', 'Ver nota')),
      ...emptyTodos(empty.items, companyName, true),
    ]),
  );
};

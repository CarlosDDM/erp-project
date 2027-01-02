import { inject } from '@angular/core';
import { forkJoin, map } from 'rxjs';
import { Api } from '../../core/api/api';
import { pending } from '@erp/comum/core/modules';
import { Session } from '@erp/comum/core/session';

/** Notas paradas e, sem nenhuma, os produtos zerados na loja. */
export default () => {
  const api = inject(Api);
  const CompanyId = inject(Session).current.companyId;
  const notes = (Status: 'Divergent' | 'Counted' | 'AwaitingCount') =>
    api.get('/api/Receipt', { query: { CompanyId, Status, PageSize: 1 } });

  return forkJoin({
    divergent: notes('Divergent'),
    counted: notes('Counted'),
    awaiting: notes('AwaitingCount'),
    stock: api.get('/api/Stock', { query: { CompanyId, OnlyOutOfStock: true, PageSize: 1 } }),
  }).pipe(
    map(
      ({ divergent, counted, awaiting, stock }) =>
        pending(divergent.totalCount, 'entrada com divergência', 'entradas com divergência') ??
        pending(counted.totalCount, 'entrada para concluir', 'entradas para concluir') ??
        pending(
          awaiting.totalCount,
          'entrada aguardando conferência',
          'entradas aguardando conferência',
          'neutral',
        ) ??
        // A API antiga ignora o filtro e devolve um saldo qualquer.
        pending(
          stock.items[0]?.quantity === 0 ? stock.totalCount : 0,
          'produto sem saldo',
          'produtos sem saldo',
        ),
    ),
  );
};

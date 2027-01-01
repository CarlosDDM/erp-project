import { inject } from '@angular/core';
import { map } from 'rxjs';
import { Api } from '../../core/api/api';
import { pending } from '../../core/modules';
import { Session } from '../../core/session';

/** Produtos zerados na loja. */
export default () =>
  inject(Api)
    .get('/api/Stock', {
      query: { CompanyId: inject(Session).current.companyId, OnlyOutOfStock: true, PageSize: 1 },
    })
    .pipe(
      map(({ items, totalCount }) =>
        pending(
          // A API antiga ignora o filtro e devolve um saldo qualquer.
          items[0]?.quantity === 0 ? totalCount : 0,
          'produto sem saldo',
          'produtos sem saldo',
        ),
      ),
    );

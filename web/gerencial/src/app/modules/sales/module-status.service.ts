import { inject } from '@angular/core';
import { map } from 'rxjs';
import { Api } from '../../core/api/api';
import { pending } from '@erp/comum/core/modules';
import { Session } from '@erp/comum/core/session';

/** Devoluções esperando aprovação na loja. */
export default () =>
  inject(Api)
    .get('/api/Devolution', {
      query: { CompanyId: inject(Session).current.companyId, OnlyPending: true, PageSize: 1 },
    })
    .pipe(
      map(({ items, totalCount }) =>
        pending(
          // A API antiga ignora o filtro: sem a confirmação no item, não afirma nada.
          items[0]?.hasPendingItems ? totalCount : 0,
          'devolução para aprovar',
          'devoluções para aprovar',
          'neutral',
        ),
      ),
    );

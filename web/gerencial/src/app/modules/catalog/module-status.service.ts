import { inject } from '@angular/core';
import { map } from 'rxjs';
import { Api } from '../../core/api/api';
import { pending } from '@erp/comum/core/modules';
import { Session } from '@erp/comum/core/session';

/** Produtos que o PDV não consegue vender por falta de preço. */
export default () =>
  inject(Api)
    .get('/api/Product', {
      query: { CompanyId: inject(Session).current.companyId, WithoutPrice: true, PageSize: 1 },
    })
    .pipe(
      map(({ items, totalCount }) =>
        pending(
          // A API antiga ignora o filtro e devolve um produto com preço.
          items[0] && !items[0].currentPrice ? totalCount : 0,
          'produto sem preço',
          'produtos sem preço',
        ),
      ),
    );

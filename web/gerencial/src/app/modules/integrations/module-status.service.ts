import { inject } from '@angular/core';
import { map } from 'rxjs';
import { Api } from '../../core/api/api';
import { pending } from '@erp/comum/core/modules';
import { Session } from '@erp/comum/core/session';

/** Pedidos da loja com erro, esperando aprovação ou para conferir. */
export default () =>
  inject(Api)
    .get('/api/InboundOrder', {
      query: { CompanyId: inject(Session).current.companyId, OnlyProblems: true, PageSize: 1 },
    })
    .pipe(map(({ totalCount }) => pending(totalCount, 'pedido com erro', 'pedidos com erro')));

import { inject } from '@angular/core';
import { map } from 'rxjs';
import { Api } from '../../core/api/api';
import { lastDays, toInstants } from '../../core/dates';
import type { ModuleStatus } from '../../core/modules';
import { Session } from '../../core/session';

/** Vendas pagas hoje na loja. */
export default () =>
  inject(Api)
    .get('/api/Order', {
      query: {
        CompanyId: inject(Session).current.companyId,
        Status: 'Approved',
        PageSize: 1,
        ...toInstants(lastDays(1)),
      },
    })
    .pipe(
      map(({ totalCount: n }): ModuleStatus => ({
        value: String(n),
        label: n === 1 ? 'venda hoje' : 'vendas hoje',
      })),
    );

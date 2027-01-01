import { inject } from '@angular/core';
import { map } from 'rxjs';
import { Api } from '../../core/api/api';
import type { ModuleStatus } from '../../core/modules';
import { Session } from '../../core/session';

/** Produtos com saldo na loja. */
export default () =>
  inject(Api)
    .get('/api/Stock', {
      query: { CompanyId: inject(Session).current.companyId, OnlyAvailable: true, PageSize: 1 },
    })
    .pipe(
      map(({ totalCount: n }): ModuleStatus => ({
        value: String(n),
        label: n === 1 ? 'produto com saldo' : 'produtos com saldo',
      })),
    );

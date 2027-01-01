import { inject } from '@angular/core';
import { map } from 'rxjs';
import { Api } from '../../core/api/api';
import type { ModuleStatus } from '../../core/modules';

/** Lojas ativas da rede. */
export default () =>
  inject(Api)
    .get('/api/Company', { query: { PageSize: 1 } })
    .pipe(
      map(({ totalCount: n }): ModuleStatus => ({
        value: String(n),
        label: n === 1 ? 'loja ativa' : 'lojas ativas',
      })),
    );

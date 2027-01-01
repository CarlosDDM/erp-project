import { inject } from '@angular/core';
import { map } from 'rxjs';
import { Api } from '../../core/api/api';
import type { ModuleStatus } from '../../core/modules';

/** Tamanho do catálogo. */
export default () =>
  inject(Api)
    .get('/api/Product', { query: { PageSize: 1 } })
    .pipe(
      map(({ totalCount: n }): ModuleStatus => ({
        value: String(n),
        label: n === 1 ? 'produto cadastrado' : 'produtos cadastrados',
      })),
    );

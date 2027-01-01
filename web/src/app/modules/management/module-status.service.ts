import { inject } from '@angular/core';
import { map } from 'rxjs';
import { Api } from '../../core/api/api';
import type { ModuleStatus } from '../../core/modules';
import { Session } from '../../core/session';

/** Preços que estão abaixo do que o markup pede. */
export default () =>
  inject(Api)
    .get('/api/Pricing', {
      query: {
        CompanyId: inject(Session).current.companyId,
        OnlyBelowRecommended: true,
        PageSize: 1,
      },
    })
    .pipe(
      map(({ totalCount: n }): ModuleStatus => ({
        value: String(n),
        label: n === 1 ? 'preço abaixo do recomendado' : 'preços abaixo do recomendado',
        alert: n > 0,
      })),
    );

import { inject } from '@angular/core';
import { map } from 'rxjs';
import { Api } from '../../core/api/api';
import { pending } from '@erp/comum/core/modules';
import { Session } from '@erp/comum/core/session';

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
      map(({ totalCount }) =>
        pending(totalCount, 'preço abaixo do recomendado', 'preços abaixo do recomendado'),
      ),
    );

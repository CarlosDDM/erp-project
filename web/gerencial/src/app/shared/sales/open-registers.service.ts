import { Injectable, inject } from '@angular/core';
import { map } from 'rxjs';
import { PAGE_SIZE, allPages } from '@erp/comum/core/all-pages';
import { Api } from '../../core/api/api';

/** Os caixas abertos agora, na tela inicial e no Resumo. */
@Injectable({ providedIn: 'root' })
export class OpenRegistersService {
  private readonly api = inject(Api);

  list(companyId: number | null) {
    return allPages((Page) =>
      this.api.get('/api/CashSession', {
        query: {
          CompanyId: companyId ?? undefined,
          Status: 'Open',
          Page,
          PageSize: PAGE_SIZE,
        },
      }),
    ).pipe(map((items) => ({ items })));
  }
}

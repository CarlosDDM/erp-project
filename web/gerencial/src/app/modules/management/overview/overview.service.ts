import { Injectable, inject } from '@angular/core';
import { Api } from '../../../core/api/api';

/** O que só o Resumo consulta; os avisos vêm de shared/todo e os caixas, de shared/sales. */
@Injectable()
export class OverviewService {
  private readonly api = inject(Api);

  /** Vendas pagas entre os dois instantes; só o total interessa. */
  paidSales(companyId: number | null, From: string | undefined, To: string | undefined) {
    return this.api.get('/api/Order', {
      query: {
        CompanyId: companyId ?? undefined,
        Status: 'Approved',
        From,
        To,
        PageSize: 1,
      },
    });
  }
}

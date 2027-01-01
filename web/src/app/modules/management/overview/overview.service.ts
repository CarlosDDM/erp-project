import { Injectable, inject } from '@angular/core';
import { Api } from '../../../core/api/api';

/** Avisos do resumo. Consulta o que precisa sem depender dos módulos de vendas e catálogo. */
@Injectable()
export class OverviewService {
  private readonly api = inject(Api);

  openRegisters(companyId: number | null) {
    return this.api.get('/api/CashSession', {
      query: { CompanyId: companyId ?? undefined, Status: 'Open', PageSize: 8 },
    });
  }

  /** Só o total interessa, por isso a página tem um item. */
  pricesBelowRecommended(companyId: number) {
    return this.api.get('/api/Pricing', {
      query: { CompanyId: companyId, OnlyBelowRecommended: true, PageSize: 1 },
    });
  }
}

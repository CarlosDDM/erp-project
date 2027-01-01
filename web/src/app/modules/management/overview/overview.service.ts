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

  pricesBelowRecommended(companyId: number) {
    return this.api.get('/api/Pricing', {
      query: { CompanyId: companyId, OnlyBelowRecommended: true, PageSize: 100 },
    });
  }

  outOfStock(companyId: number) {
    return this.api.get('/api/Stock', {
      query: { CompanyId: companyId, OnlyOutOfStock: true, PageSize: 20 },
    });
  }

  blockedForSale() {
    return this.api.get('/api/Product', { query: { Blocked: 'Sale', PageSize: 20 } });
  }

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

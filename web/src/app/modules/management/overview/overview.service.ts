import { Injectable, inject } from '@angular/core';
import { map } from 'rxjs';
import { PAGE_SIZE, allPages } from '../../../core/all-pages';
import { Api } from '../../../core/api/api';

/** Avisos do resumo. Consulta o que precisa sem depender dos módulos de vendas e catálogo. */
@Injectable()
export class OverviewService {
  private readonly api = inject(Api);

  openRegisters(companyId: number | null) {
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

  /** Basta a primeira página: a API traz na frente o que dá prejuízo, e o total conta o resto. */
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

  /** Todos: quem filtra pela loja é a tela, e o bloqueio desta loja pode estar no fim da lista. */
  blockedForSale() {
    return allPages((Page) =>
      this.api.get('/api/Product', { query: { Blocked: 'Sale', Page, PageSize: PAGE_SIZE } }),
    ).pipe(map((items) => ({ items })));
  }

  /** Pedidos de canais com erro ou esperando alguém; só o total interessa. */
  inboundProblems(companyId: number) {
    return this.api.get('/api/InboundOrder', {
      query: { CompanyId: companyId, OnlyProblems: true, PageSize: 1 },
    });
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

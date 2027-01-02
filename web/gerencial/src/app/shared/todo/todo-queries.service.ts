import { Injectable, inject } from '@angular/core';
import { map } from 'rxjs';
import { PAGE_SIZE, allPages } from '@erp/comum/core/all-pages';
import { Api } from '../../core/api/api';

/** As consultas das regras de "Para resolver", sem depender dos módulos donos das telas. */
@Injectable({ providedIn: 'root' })
export class TodoQueries {
  private readonly api = inject(Api);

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
}

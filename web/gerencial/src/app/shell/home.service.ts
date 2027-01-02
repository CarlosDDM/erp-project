import { Injectable, inject } from '@angular/core';
import { forkJoin, map } from 'rxjs';
import { Api } from '../core/api/api';
import { toInputDate, toInstants } from '@erp/comum/core/dates';

/** Os números da tela inicial, da loja do operador. */
@Injectable({ providedIn: 'root' })
export class HomeService {
  private readonly api = inject(Api);

  soldToday(companyId: number) {
    const today = toInputDate(new Date());
    const { From, To } = toInstants({ from: today, to: today });
    return forkJoin({
      report: this.api.get('/api/Report/sales', {
        query: { CompanyId: companyId, From: today, To: today, groupBy: 'Day' },
      }),
      orders: this.api.get('/api/Order', {
        query: { CompanyId: companyId, Status: 'Approved', From, To, PageSize: 1 },
      }),
    }).pipe(
      map(({ report, orders }) => ({ revenue: report.total.revenue, count: orders.totalCount })),
    );
  }

  /** O que já foi feito na loja, para orientar quem está começando. */
  progress(companyId: number) {
    return forkJoin({
      products: this.api.get('/api/Product', { query: { PageSize: 1 } }),
      stock: this.api.get('/api/Stock', { query: { CompanyId: companyId, PageSize: 1 } }),
      sales: this.api.get('/api/Order', {
        query: { CompanyId: companyId, Status: 'Approved', PageSize: 1 },
      }),
    }).pipe(
      map(({ products, stock, sales }) => ({
        hasProducts: products.totalCount > 0,
        hasStock: stock.totalCount > 0,
        // Quem já vendeu não está mais começando.
        starting: !sales.totalCount && (!products.totalCount || !stock.totalCount),
      })),
    );
  }
}

import { Injectable, inject } from '@angular/core';
import { Api, BodyOf, QueryOf } from '../../../core/api/api';

/** Saldos, movimentações e ajustes. */
@Injectable()
export class StockService {
  private readonly api = inject(Api);

  balances(query: QueryOf<'/api/Stock'>) {
    return this.api.get('/api/Stock', { query });
  }

  movements(query: QueryOf<'/api/Stock/movements'>) {
    return this.api.get('/api/Stock/movements', { query });
  }

  adjust(body: BodyOf<'post', '/api/Stock/adjustments'>) {
    return this.api.post('/api/Stock/adjustments', { body });
  }
}

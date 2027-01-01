import { Injectable, inject } from '@angular/core';
import { Api, BodyOf, QueryOf } from '../../core/api/api';

/** Transferências entre lojas. */
@Injectable()
export class TransfersService {
  private readonly api = inject(Api);

  list(query: QueryOf<'/api/StockTransfer'>) {
    return this.api.get('/api/StockTransfer', { query });
  }

  blockedForEntry() {
    return this.api.get('/api/Product', { query: { Blocked: 'StockEntry', PageSize: 100 } });
  }

  find(id: number) {
    return this.api.get('/api/StockTransfer/{id}', { path: { id } });
  }

  create(body: BodyOf<'post', '/api/StockTransfer'>) {
    return this.api.post('/api/StockTransfer', { body });
  }

  send(id: number, body: BodyOf<'patch', '/api/StockTransfer/{id}/send'>) {
    return this.api.patch('/api/StockTransfer/{id}/send', { path: { id }, body });
  }

  receive(id: number, body: BodyOf<'patch', '/api/StockTransfer/{id}/receive'>) {
    return this.api.patch('/api/StockTransfer/{id}/receive', { path: { id }, body });
  }

  cancel(id: number) {
    return this.api.patch('/api/StockTransfer/{id}/cancel', { path: { id } });
  }
}

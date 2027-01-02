import { Injectable } from '@angular/core';
import { BodyFor, QueryFor, injectApi } from '../core/api';
import type { SalesContract } from './contract';

/** Consulta e cancelamento de vendas já registradas. */
@Injectable({ providedIn: 'root' })
export class OrdersService {
  private readonly api = injectApi<SalesContract>();

  list(query: QueryFor<SalesContract, '/api/Order'>) {
    return this.api.get('/api/Order', { query });
  }

  find(id: number) {
    return this.api.get('/api/Order/{id}', { path: { id } });
  }

  cancel(id: number, body: BodyFor<SalesContract, 'post', '/api/Order/{id}/cancel'>) {
    return this.api.post('/api/Order/{id}/cancel', { path: { id }, body });
  }
}

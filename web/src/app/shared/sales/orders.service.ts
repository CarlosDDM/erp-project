import { Injectable, inject } from '@angular/core';
import { Api, BodyOf, QueryOf } from '../../core/api/api';

/** Consulta e cancelamento de vendas já registradas. */
@Injectable({ providedIn: 'root' })
export class OrdersService {
  private readonly api = inject(Api);

  list(query: QueryOf<'/api/Order'>) {
    return this.api.get('/api/Order', { query });
  }

  find(id: number) {
    return this.api.get('/api/Order/{id}', { path: { id } });
  }

  cancel(id: number, body: BodyOf<'post', '/api/Order/{id}/cancel'>) {
    return this.api.post('/api/Order/{id}/cancel', { path: { id }, body });
  }
}

import { Injectable, inject } from '@angular/core';
import { Api, BodyOf, QueryOf } from '../../../core/api/api';

/** A venda em andamento, do primeiro item ao pagamento. */
@Injectable()
export class SaleService {
  private readonly api = inject(Api);

  list(query: QueryOf<'/api/Order'>) {
    return this.api.get('/api/Order', { query });
  }

  find(id: number) {
    return this.api.get('/api/Order/{id}', { path: { id } });
  }

  create(body: BodyOf<'post', '/api/Order'>) {
    return this.api.post('/api/Order', { body });
  }

  addItem(id: number, body: BodyOf<'post', '/api/Order/{id}/items'>) {
    return this.api.post('/api/Order/{id}/items', { path: { id }, body });
  }

  updateItem(
    id: number,
    productId: number,
    body: BodyOf<'put', '/api/Order/{id}/items/{productId}'>,
  ) {
    return this.api.put('/api/Order/{id}/items/{productId}', { path: { id, productId }, body });
  }

  removeItem(id: number, productId: number) {
    return this.api.delete('/api/Order/{id}/items/{productId}', { path: { id, productId } });
  }

  checkout(id: number, body: BodyOf<'post', '/api/Order/{id}/checkout'>) {
    return this.api.post('/api/Order/{id}/checkout', { path: { id }, body });
  }

  cancel(id: number, body: BodyOf<'post', '/api/Order/{id}/cancel'>) {
    return this.api.post('/api/Order/{id}/cancel', { path: { id }, body });
  }
}

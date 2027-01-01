import { Injectable, inject } from '@angular/core';
import { Api, BodyOf, QueryOf } from '../../core/api/api';

/** Compras de fornecedores. */
@Injectable()
export class PurchasesService {
  private readonly api = inject(Api);

  list(query: QueryOf<'/api/Purchase'>) {
    return this.api.get('/api/Purchase', { query });
  }

  create(body: BodyOf<'post', '/api/Purchase'>) {
    return this.api.post('/api/Purchase', { body });
  }
}

import { Injectable, inject } from '@angular/core';
import { Api, QueryOf } from '../../../core/api/api';

/** Produtos e departamentos mostrados na prateleira do PDV. */
@Injectable()
export class ShelfService {
  private readonly api = inject(Api);

  products(query: QueryOf<'/api/Product'>) {
    return this.api.get('/api/Product', { query });
  }

  categories() {
    return this.api.get('/api/Category');
  }
}

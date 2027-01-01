import { Injectable, inject } from '@angular/core';
import { Api, QueryOf, Schema } from '../../../core/api/api';
import type { Product } from '../../../shared/catalog/product-search';

// O endereço é o mesmo do Gerencial, mas o PDV responde enxuto: a compilação quebra se a resposta dele
// deixar de ter o que as telas leem.
type Reads<T extends Product> = T;
export type ShelfProductResponse = Reads<Schema['PdvProductResponse']>;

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

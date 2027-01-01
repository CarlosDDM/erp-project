import { Injectable, inject } from '@angular/core';
import { Api, BodyOf, QueryOf } from '../../../core/api/api';

/** Custos, markup, preço recomendado e preço de venda. */
@Injectable()
export class PricingService {
  private readonly api = inject(Api);

  list(query: QueryOf<'/api/Pricing'>) {
    return this.api.get('/api/Pricing', { query });
  }

  setPrice(body: BodyOf<'post', '/api/SellingPrice'>) {
    return this.api.post('/api/SellingPrice', { body });
  }

  /** Nulo volta a herdar o markup da categoria. */
  setProductMarkup(productId: number, markupPercent: number | null) {
    return this.api.put('/api/Product/{id}/markup', {
      path: { id: productId },
      body: { markupPercent },
    });
  }

  /** A API troca a categoria inteira, por isso o nome e o nível acima vão junto, sem mudar. */
  setCategoryMarkup(
    id: number,
    name: string,
    parentCategoryId: number | null,
    markupPercent: number | null,
  ) {
    return this.api.put('/api/Category/{id}', {
      path: { id },
      body: { name, parentCategoryId, markupPercent },
    });
  }
}

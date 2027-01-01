import { Injectable, inject } from '@angular/core';
import { Api, BodyOf, QueryOf } from '../../core/api/api';

/** Custos, markup, preço recomendado e preço de venda. */
@Injectable()
export class PricingService {
  private readonly api = inject(Api);

  list(query: QueryOf<'/api/Pricing'>) {
    return this.api.get('/api/Pricing', { query });
  }

  find(productId: number, query: QueryOf<'/api/Pricing/{productId}'>) {
    return this.api.get('/api/Pricing/{productId}', { path: { productId }, query });
  }

  setPrice(body: BodyOf<'post', '/api/SellingPrice'>) {
    return this.api.post('/api/SellingPrice', { body });
  }
}

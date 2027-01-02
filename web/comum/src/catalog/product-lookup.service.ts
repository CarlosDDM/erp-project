import { Injectable } from '@angular/core';
import { QueryFor, injectApi } from '../core/api';
import type { ProductContract } from './contract';

/** Busca de produto usada em qualquer tela. */
@Injectable({ providedIn: 'root' })
export class ProductLookupService {
  private readonly api = injectApi<ProductContract>();

  search(query: QueryFor<ProductContract, '/api/Product'>) {
    return this.api.get('/api/Product', { query });
  }

  byBarcode(barcode: string, query: QueryFor<ProductContract, '/api/Product/barcode/{barcode}'>) {
    return this.api.get('/api/Product/barcode/{barcode}', { path: { barcode }, query });
  }
}

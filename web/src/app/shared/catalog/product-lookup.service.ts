import { Injectable, inject } from '@angular/core';
import { Api, QueryOf } from '../../core/api/api';

/** Busca de produto usada em qualquer tela. */
@Injectable({ providedIn: 'root' })
export class ProductLookupService {
  private readonly api = inject(Api);

  search(query: QueryOf<'/api/Product'>) {
    return this.api.get('/api/Product', { query });
  }

  byBarcode(barcode: string, query: QueryOf<'/api/Product/barcode/{barcode}'>) {
    return this.api.get('/api/Product/barcode/{barcode}', { path: { barcode }, query });
  }
}

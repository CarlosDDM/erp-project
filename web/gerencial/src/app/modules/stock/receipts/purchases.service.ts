import { Injectable, inject } from '@angular/core';
import { Api, QueryOf } from '../../../core/api/api';

/** Compras anteriores à entrada com nota. As novas são geradas ao concluir uma entrada. */
@Injectable()
export class PurchasesService {
  private readonly api = inject(Api);

  list(query: QueryOf<'/api/Purchase'>) {
    return this.api.get('/api/Purchase', { query: { ...query, WithoutReceipt: true } });
  }
}

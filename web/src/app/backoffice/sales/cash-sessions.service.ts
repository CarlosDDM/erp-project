import { Injectable, inject } from '@angular/core';
import { Api, QueryOf } from '../../core/api/api';

/** Consulta dos caixas de todas as lojas. */
@Injectable()
export class CashSessionsService {
  private readonly api = inject(Api);

  list(query: QueryOf<'/api/CashSession'>) {
    return this.api.get('/api/CashSession', { query });
  }

  find(id: number) {
    return this.api.get('/api/CashSession/{id}', { path: { id } });
  }
}

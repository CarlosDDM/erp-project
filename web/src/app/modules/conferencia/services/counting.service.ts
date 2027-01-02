import { Injectable, inject } from '@angular/core';
import { Api, BodyOf } from '../../../core/api/api';

/** As chamadas da contagem. Nenhuma resposta diz o que a nota espera. */
@Injectable({ providedIn: 'root' })
export class CountingService {
  private readonly api = inject(Api);

  notes(companyId: number) {
    return this.api.get('/api/Counting', { query: { companyId } });
  }

  note(id: number) {
    return this.api.get('/api/Counting/{id}', { path: { id } });
  }

  products(search: string) {
    return this.api.get('/api/Counting/products', { query: { search } });
  }

  read(id: number, body: BodyOf<'post', '/api/Counting/{id}/reads'>) {
    return this.api.post('/api/Counting/{id}/reads', { path: { id }, body });
  }

  finish(id: number, body: BodyOf<'post', '/api/Counting/{id}/finish'>) {
    return this.api.post('/api/Counting/{id}/finish', { path: { id }, body });
  }
}

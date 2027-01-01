import { Injectable, inject } from '@angular/core';
import { Api, BodyOf, QueryOf } from '../../core/api/api';

/** Devoluções e reembolsos. */
@Injectable({ providedIn: 'root' })
export class ReturnsService {
  private readonly api = inject(Api);

  list(query: QueryOf<'/api/Devolution'>) {
    return this.api.get('/api/Devolution', { query });
  }

  find(id: number) {
    return this.api.get('/api/Devolution/{id}', { path: { id } });
  }

  create(body: BodyOf<'post', '/api/Devolution'>) {
    return this.api.post('/api/Devolution', { body });
  }

  approve(id: number, body: BodyOf<'patch', '/api/Devolution/{id}/approve'>) {
    return this.api.patch('/api/Devolution/{id}/approve', { path: { id }, body });
  }

  cancel(id: number, body: BodyOf<'patch', '/api/Devolution/{id}/cancel'>) {
    return this.api.patch('/api/Devolution/{id}/cancel', { path: { id }, body });
  }
}

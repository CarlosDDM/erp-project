import { Injectable } from '@angular/core';
import { BodyFor, QueryFor, injectApi } from '../core/api';
import type { SalesContract } from './contract';

/** Devoluções e reembolsos. */
@Injectable({ providedIn: 'root' })
export class ReturnsService {
  private readonly api = injectApi<SalesContract>();

  list(query: QueryFor<SalesContract, '/api/Devolution'>) {
    return this.api.get('/api/Devolution', { query });
  }

  find(id: number) {
    return this.api.get('/api/Devolution/{id}', { path: { id } });
  }

  create(body: BodyFor<SalesContract, 'post', '/api/Devolution'>) {
    return this.api.post('/api/Devolution', { body });
  }

  approve(id: number, body: BodyFor<SalesContract, 'patch', '/api/Devolution/{id}/approve'>) {
    return this.api.patch('/api/Devolution/{id}/approve', { path: { id }, body });
  }

  cancel(id: number, body: BodyFor<SalesContract, 'patch', '/api/Devolution/{id}/cancel'>) {
    return this.api.patch('/api/Devolution/{id}/cancel', { path: { id }, body });
  }
}

import { Injectable, inject } from '@angular/core';
import { Api, QueryOf } from '../../../core/api/api';

export type InboundAction = 'reprocess' | 'approve' | 'reject' | 'review';

/** Pedidos recebidos dos canais. */
@Injectable()
export class InboundService {
  private readonly api = inject(Api);

  list(query: QueryOf<'/api/InboundOrder'>) {
    return this.api.get('/api/InboundOrder', { query });
  }

  find(id: number) {
    return this.api.get('/api/InboundOrder/{id}', { path: { id } });
  }

  payload(id: number) {
    return this.api.get('/api/InboundOrder/{id}/payload', { path: { id } });
  }

  act(id: number, action: InboundAction, userId: number, reason?: string) {
    const options = { path: { id }, body: { userId, reason: reason ?? null } };
    switch (action) {
      case 'reprocess':
        return this.api.post('/api/InboundOrder/{id}/reprocess', options);
      case 'approve':
        return this.api.post('/api/InboundOrder/{id}/approve', options);
      case 'reject':
        return this.api.post('/api/InboundOrder/{id}/reject', options);
      case 'review':
        return this.api.post('/api/InboundOrder/{id}/review', options);
    }
  }
}

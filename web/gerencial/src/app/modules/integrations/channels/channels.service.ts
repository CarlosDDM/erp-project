import { Injectable, inject } from '@angular/core';
import { Api, BodyOf } from '../../../core/api/api';

/** Canais de venda de fora do PDV. */
@Injectable()
export class ChannelsService {
  private readonly api = inject(Api);

  list() {
    return this.api.get('/api/SalesChannel');
  }

  create(body: BodyOf<'post', '/api/SalesChannel'>) {
    return this.api.post('/api/SalesChannel', { body });
  }

  update(id: number, body: BodyOf<'put', '/api/SalesChannel/{id}'>) {
    return this.api.put('/api/SalesChannel/{id}', { path: { id }, body });
  }

  newKey(id: number) {
    return this.api.post('/api/SalesChannel/{id}/key', { path: { id } });
  }

  setSecret(id: number, secret: string) {
    return this.api.put('/api/SalesChannel/{id}/secret', { path: { id }, body: { secret } });
  }

  setEnabled(id: number, enabled: boolean) {
    return enabled
      ? this.api.patch('/api/SalesChannel/{id}/enable', { path: { id } })
      : this.api.patch('/api/SalesChannel/{id}/disable', { path: { id } });
  }
}

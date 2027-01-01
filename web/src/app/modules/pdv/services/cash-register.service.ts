import { Injectable, inject } from '@angular/core';
import { Api, BodyOf, QueryOf } from '../../../core/api/api';

/** Caixa do operador. */
@Injectable()
export class CashRegisterService {
  private readonly api = inject(Api);

  current(query: QueryOf<'/api/CashSession/current'>) {
    return this.api.get('/api/CashSession/current', { query });
  }

  /** Só responde depois do caixa fechado por este operador. */
  closing(id: number, userId: number) {
    return this.api.get('/api/CashSession/{id}/closing', { path: { id }, query: { userId } });
  }

  open(body: BodyOf<'post', '/api/CashSession/open'>) {
    return this.api.post('/api/CashSession/open', { body });
  }

  supply(id: number, body: BodyOf<'post', '/api/CashSession/{id}/supply'>) {
    return this.api.post('/api/CashSession/{id}/supply', { path: { id }, body });
  }

  withdraw(id: number, body: BodyOf<'post', '/api/CashSession/{id}/withdrawal'>) {
    return this.api.post('/api/CashSession/{id}/withdrawal', { path: { id }, body });
  }

  close(id: number, body: BodyOf<'post', '/api/CashSession/{id}/close'>) {
    return this.api.post('/api/CashSession/{id}/close', { path: { id }, body });
  }
}

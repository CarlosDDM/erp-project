import { Injectable, inject } from '@angular/core';
import { catchError, filter, from, mergeMap, of, throwError, toArray } from 'rxjs';
import { Api, ApiError, BodyOf, QueryOf, Schema } from '../../../core/api/api';

/** Transferências entre lojas. */
@Injectable()
export class TransfersService {
  private readonly api = inject(Api);

  list(query: QueryOf<'/api/StockTransfer'>) {
    return this.api.get('/api/StockTransfer', { query });
  }

  /** Só os produtos da transferência, para nenhum bloqueio ficar de fora por causa do tamanho da lista. */
  products(ids: number[]) {
    return from(ids).pipe(
      mergeMap(
        (id) =>
          this.api.get('/api/Product/{id}', { path: { id } }).pipe(
            // Um produto excluído não tem bloqueio a avisar.
            catchError((e: ApiError) => (e.status === 404 ? of(null) : throwError(() => e))),
          ),
        4,
      ),
      filter((p): p is Schema['ProductResponse'] => p !== null),
      toArray(),
    );
  }

  find(id: number) {
    return this.api.get('/api/StockTransfer/{id}', { path: { id } });
  }

  create(body: BodyOf<'post', '/api/StockTransfer'>) {
    return this.api.post('/api/StockTransfer', { body });
  }

  send(id: number, body: BodyOf<'patch', '/api/StockTransfer/{id}/send'>) {
    return this.api.patch('/api/StockTransfer/{id}/send', { path: { id }, body });
  }

  receive(id: number, body: BodyOf<'patch', '/api/StockTransfer/{id}/receive'>) {
    return this.api.patch('/api/StockTransfer/{id}/receive', { path: { id }, body });
  }

  cancel(id: number) {
    return this.api.patch('/api/StockTransfer/{id}/cancel', { path: { id } });
  }
}

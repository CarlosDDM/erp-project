import { Injectable, inject } from '@angular/core';
import { catchError, filter, from, mergeMap, of, throwError, toArray } from 'rxjs';
import { Api, ApiError, BodyOf, QueryOf, Schema } from '../../../core/api/api';

/** Entradas de mercadoria. */
@Injectable()
export class ReceiptsService {
  private readonly api = inject(Api);

  list(query: QueryOf<'/api/Receipt'>) {
    return this.api.get('/api/Receipt', { query });
  }

  find(id: number) {
    return this.api.get('/api/Receipt/{id}', { path: { id } });
  }

  create(body: BodyOf<'post', '/api/Receipt'>) {
    return this.api.post('/api/Receipt', { body });
  }

  update(id: number, body: BodyOf<'put', '/api/Receipt/{id}'>) {
    return this.api.put('/api/Receipt/{id}', { path: { id }, body });
  }

  send(id: number, body: BodyOf<'post', '/api/Receipt/{id}/send'>) {
    return this.api.post('/api/Receipt/{id}/send', { path: { id }, body });
  }

  recount(id: number, body: BodyOf<'post', '/api/Receipt/{id}/recount'>) {
    return this.api.post('/api/Receipt/{id}/recount', { path: { id }, body });
  }

  resolve(id: number, body: BodyOf<'post', '/api/Receipt/{id}/decisions'>) {
    return this.api.post('/api/Receipt/{id}/decisions', { path: { id }, body });
  }

  complete(id: number, body: BodyOf<'post', '/api/Receipt/{id}/complete'>) {
    return this.api.post('/api/Receipt/{id}/complete', { path: { id }, body });
  }

  cancel(id: number, body: BodyOf<'post', '/api/Receipt/{id}/cancel'>) {
    return this.api.post('/api/Receipt/{id}/cancel', { path: { id }, body });
  }

  reverse(id: number, body: BodyOf<'post', '/api/Receipt/{id}/reverse'>) {
    return this.api.post('/api/Receipt/{id}/reverse', { path: { id }, body });
  }

  /** Se a loja confere a mercadoria antes de dar entrada. */
  options(companyId: number) {
    return this.api.get('/api/Options', { query: { companyId } });
  }

  /** Os produtos da nota, para as embalagens e os bloqueios. Um excluído fica de fora. */
  products(ids: number[]) {
    return from(ids).pipe(
      mergeMap(
        (id) =>
          this.api
            .get('/api/Product/{id}', { path: { id } })
            .pipe(catchError((e: ApiError) => (e.status === 404 ? of(null) : throwError(() => e)))),
        4,
      ),
      filter((p): p is Schema['ProductResponse'] => p !== null),
      toArray(),
    );
  }
}

import { Injectable, inject } from '@angular/core';
import { Api, BodyOf, QueryOf } from '../../core/api/api';

/** Cadastro de produtos. */
@Injectable()
export class ProductsService {
  private readonly api = inject(Api);

  list(query: QueryOf<'/api/Product'>) {
    return this.api.get('/api/Product', { query });
  }

  find(id: number, query: QueryOf<'/api/Product/{id}'>) {
    return this.api.get('/api/Product/{id}', { path: { id }, query });
  }

  create(body: BodyOf<'post', '/api/Product'>) {
    return this.api.post('/api/Product', { body });
  }

  update(id: number, body: BodyOf<'put', '/api/Product/{id}'>) {
    return this.api.put('/api/Product/{id}', { path: { id }, body });
  }

  setCategory(id: number, body: BodyOf<'put', '/api/Product/{id}/category'>) {
    return this.api.put('/api/Product/{id}/category', { path: { id }, body });
  }

  setMarkup(id: number, body: BodyOf<'put', '/api/Product/{id}/markup'>) {
    return this.api.put('/api/Product/{id}/markup', { path: { id }, body });
  }

  remove(id: number) {
    return this.api.delete('/api/Product/{id}', { path: { id } });
  }

  uploadImage(id: number, file: File) {
    return this.api.uploadProductImage(id, file);
  }
}

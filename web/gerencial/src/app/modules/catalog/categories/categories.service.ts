import { Injectable, inject } from '@angular/core';
import { Api, BodyOf } from '../../../core/api/api';

/** Departamentos, seções e categorias. */
@Injectable()
export class CategoriesService {
  private readonly api = inject(Api);

  create(body: BodyOf<'post', '/api/Category'>) {
    return this.api.post('/api/Category', { body });
  }

  update(id: number, body: BodyOf<'put', '/api/Category/{id}'>) {
    return this.api.put('/api/Category/{id}', { path: { id }, body });
  }

  remove(id: number) {
    return this.api.delete('/api/Category/{id}', { path: { id } });
  }
}

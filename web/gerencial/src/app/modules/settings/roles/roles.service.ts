import { Injectable, inject } from '@angular/core';
import { Api, BodyOf } from '../../../core/api/api';

/** Perfis. */
@Injectable()
export class RolesService {
  private readonly api = inject(Api);

  create(body: BodyOf<'post', '/api/Role'>) {
    return this.api.post('/api/Role', { body });
  }

  update(id: number, body: BodyOf<'put', '/api/Role/{id}'>) {
    return this.api.put('/api/Role/{id}', { path: { id }, body });
  }
}

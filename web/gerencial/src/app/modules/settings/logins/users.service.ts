import { Injectable, inject } from '@angular/core';
import { Api, BodyOf, QueryOf } from '../../../core/api/api';

/** Usuários e seus perfis em cada loja. */
@Injectable()
export class UsersService {
  private readonly api = inject(Api);

  list(query: QueryOf<'/api/User'>) {
    return this.api.get('/api/User', { query });
  }

  find(id: number) {
    return this.api.get('/api/User/{id}', { path: { id } });
  }

  create(body: BodyOf<'post', '/api/User'>) {
    return this.api.post('/api/User', { body });
  }

  update(id: number, body: BodyOf<'put', '/api/User/{id}'>) {
    return this.api.put('/api/User/{id}', { path: { id }, body });
  }

  changePassword(id: number, body: BodyOf<'put', '/api/User/{id}/password'>) {
    return this.api.put('/api/User/{id}/password', { path: { id }, body });
  }

  enable(id: number) {
    return this.api.patch('/api/User/{id}/enable', { path: { id } });
  }

  disable(id: number) {
    return this.api.patch('/api/User/{id}/disable', { path: { id } });
  }

  addCompany(id: number, body: BodyOf<'post', '/api/User/{id}/companies'>) {
    return this.api.post('/api/User/{id}/companies', { path: { id }, body });
  }

  changeRole(
    id: number,
    companyId: number,
    body: BodyOf<'put', '/api/User/{id}/companies/{companyId}'>,
  ) {
    return this.api.put('/api/User/{id}/companies/{companyId}', { path: { id, companyId }, body });
  }

  removeCompany(id: number, companyId: number) {
    return this.api.delete('/api/User/{id}/companies/{companyId}', { path: { id, companyId } });
  }
}

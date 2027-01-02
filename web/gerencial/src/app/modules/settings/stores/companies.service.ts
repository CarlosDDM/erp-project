import { Injectable, inject } from '@angular/core';
import { Api, BodyOf, QueryOf } from '../../../core/api/api';

/** Cadastro de lojas. */
@Injectable()
export class CompaniesService {
  private readonly api = inject(Api);

  list(query: QueryOf<'/api/Company'>) {
    return this.api.get('/api/Company', { query });
  }

  create(body: BodyOf<'post', '/api/Company'>) {
    return this.api.post('/api/Company', { body });
  }

  update(id: number, body: BodyOf<'put', '/api/Company/{id}'>) {
    return this.api.put('/api/Company/{id}', { path: { id }, body });
  }

  setFiscalData(id: number, body: BodyOf<'put', '/api/Company/{id}/fiscal-data'>) {
    return this.api.put('/api/Company/{id}/fiscal-data', { path: { id }, body });
  }

  enable(id: number) {
    return this.api.patch('/api/Company/{id}/enable', { path: { id } });
  }

  disable(id: number) {
    return this.api.patch('/api/Company/{id}/disable', { path: { id } });
  }
}

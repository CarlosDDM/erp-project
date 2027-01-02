import { Injectable, inject } from '@angular/core';
import { Api, BodyOf, QueryOf } from '../../../core/api/api';

/** Cadastro de fornecedores. */
@Injectable()
export class SuppliersService {
  private readonly api = inject(Api);

  list(query: QueryOf<'/api/Supplier'>) {
    return this.api.get('/api/Supplier', { query });
  }

  create(body: BodyOf<'post', '/api/Supplier'>) {
    return this.api.post('/api/Supplier', { body });
  }

  update(id: number, body: BodyOf<'put', '/api/Supplier/{id}'>) {
    return this.api.put('/api/Supplier/{id}', { path: { id }, body });
  }

  enable(id: number) {
    return this.api.patch('/api/Supplier/{id}/enable', { path: { id } });
  }

  disable(id: number) {
    return this.api.patch('/api/Supplier/{id}/disable', { path: { id } });
  }
}

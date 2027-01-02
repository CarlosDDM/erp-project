import { Injectable, inject } from '@angular/core';
import { Api, BodyOf } from '../../../core/api/api';

/** Opções do sistema: a geral e a exceção de cada loja. */
@Injectable()
export class OptionsService {
  private readonly api = inject(Api);

  find(companyId: number | null) {
    return this.api.get('/api/Options', { query: { companyId: companyId ?? undefined } });
  }

  save(companyId: number | null, body: BodyOf<'put', '/api/Options'>) {
    return companyId === null
      ? this.api.put('/api/Options', { body })
      : this.api.put('/api/Options/{companyId}', { path: { companyId }, body });
  }
}

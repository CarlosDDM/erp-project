import { Injectable, inject } from '@angular/core';
import { Api, BodyOf } from '../../core/api/api';

/** Cadastro da primeira loja, do primeiro perfil e do primeiro usuário. */
@Injectable({ providedIn: 'root' })
export class SetupService {
  private readonly api = inject(Api);

  createCompany(body: BodyOf<'post', '/api/Company'>) {
    return this.api.post('/api/Company', { body });
  }

  createRole(body: BodyOf<'post', '/api/Role'>) {
    return this.api.post('/api/Role', { body });
  }

  createUser(body: BodyOf<'post', '/api/User'>) {
    return this.api.post('/api/User', { body });
  }
}

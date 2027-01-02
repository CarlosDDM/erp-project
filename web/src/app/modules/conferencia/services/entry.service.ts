import { Injectable, inject } from '@angular/core';
import { Api } from '../../../core/api/api';

/** Lojas e operadores para a entrada da Conferência. */
@Injectable({ providedIn: 'root' })
export class EntryService {
  private readonly api = inject(Api);

  options() {
    return this.api.get('/api/Entry');
  }
}

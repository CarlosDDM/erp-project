import { Injectable, inject } from '@angular/core';
import { Api, QueryOf, cleanQuery } from '../../../core/api/api';

/** Relatórios de vendas, curva ABC e estoque. */
@Injectable()
export class ReportsService {
  private readonly api = inject(Api);

  sales(query: QueryOf<'/api/Report/sales'>) {
    return this.api.get('/api/Report/sales', { query });
  }

  abc(query: QueryOf<'/api/Report/abc'>) {
    return this.api.get('/api/Report/abc', { query });
  }

  inventory(query: QueryOf<'/api/Report/inventory'>) {
    return this.api.get('/api/Report/inventory', { query });
  }

  /** O navegador baixa direto pelo link, com os mesmos filtros da tela. */
  csvUrl(report: 'sales' | 'abc' | 'inventory', query: object): string {
    // Relativo ao <base href>, como as demais chamadas.
    return `api/Report/${report}/csv?${new URLSearchParams(cleanQuery(query))}`;
  }
}

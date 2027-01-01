import { Injectable, computed, inject } from '@angular/core';
import { catchError, of, throwError } from 'rxjs';
import { Api, ApiError } from '../core/api/api';
import { load } from '../core/load';
import { Session } from '../core/session';

/** Caixa aberto do operador, compartilhado entre as telas do PDV. */
@Injectable()
export class Register {
  private readonly api = inject(Api);
  private readonly session = inject(Session);

  readonly state = load(
    () => this.session.userId(),
    (userId) =>
      this.api.get('/api/CashSession/current', { query: { userId } }).pipe(
        // 404 é a resposta normal para quem ainda não abriu o caixa.
        catchError((e: ApiError) => (e.status === 404 ? of(null) : throwError(() => e))),
      ),
  );

  /** O operador só pode ter um caixa aberto, que pode estar em outra loja. */
  readonly open = computed(() => this.state.data() ?? null);
  readonly here = computed(() =>
    this.open()?.companyId === this.session.companyId() ? this.open() : null,
  );
}

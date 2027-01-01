import { Injectable, computed, inject } from '@angular/core';
import { catchError, of, throwError } from 'rxjs';
import { ApiError } from '../../../core/api/api';
import { CashRegisterService } from './cash-register.service';
import { load } from '../../../core/load';
import { Session } from '../../../core/session';

/** Caixa aberto do operador, compartilhado entre as telas do PDV. */
@Injectable()
export class Register {
  private readonly cashRegisterService = inject(CashRegisterService);
  private readonly session = inject(Session);

  readonly state = load(
    () => this.session.userId(),
    (userId) =>
      this.cashRegisterService.current({ userId }).pipe(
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

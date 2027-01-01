import { Injectable, computed, inject } from '@angular/core';
import { catchError, forkJoin, of, throwError } from 'rxjs';
import { ApiError } from '../../../core/api/api';
import { CashRegisterService } from './cash-register.service';
import { load } from '../../../core/load';
import { Session } from '../../../core/session';

/** Caixa aberto do operador e o que a loja pede dele, compartilhados entre as telas do PDV. */
@Injectable()
export class Register {
  private readonly cashRegisterService = inject(CashRegisterService);
  private readonly session = inject(Session);

  readonly state = load(
    () => {
      const userId = this.session.userId();
      const companyId = this.session.companyId();
      // Saindo do PDV não há quem consultar.
      return userId && companyId ? { userId, companyId } : undefined;
    },
    ({ userId, companyId }) =>
      forkJoin({
        session: this.cashRegisterService.current({ userId }).pipe(
          // 404 é a resposta normal para quem ainda não abriu o caixa.
          catchError((e: ApiError) => (e.status === 404 ? of(null) : throwError(() => e))),
        ),
        rules: this.cashRegisterService.rules(companyId),
      }),
  );

  /** O operador só pode ter um caixa aberto, que pode estar em outra loja. */
  readonly open = computed(() => this.state.data()?.session ?? null);
  readonly here = computed(() =>
    this.open()?.companyId === this.session.companyId() ? this.open() : null,
  );

  /** Pode vender: há caixa nesta loja, ou ele abre sozinho na primeira operação. */
  readonly ready = computed(
    () => !!this.here() || (!this.open() && this.state.data()?.rules.askOpeningCash === false),
  );
}

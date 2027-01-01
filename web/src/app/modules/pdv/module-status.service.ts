import { inject } from '@angular/core';
import { catchError, map, of, throwError } from 'rxjs';
import { Api, ApiError } from '../../core/api/api';
import type { ModuleStatus } from '../../core/modules';
import { Session } from '../../core/session';

const hour = new Intl.DateTimeFormat('pt-BR', { timeStyle: 'short' });
const closed: ModuleStatus = { value: 'Fechado', label: 'Abra o caixa para vender' };

/** Situação do caixa do operador. */
export default () =>
  inject(Api)
    .get('/api/CashSession/current', { query: { userId: inject(Session).current.userId } })
    .pipe(
      map((s): ModuleStatus => ({
        value: 'Aberto',
        label: `Seu caixa, desde ${hour.format(new Date(s.openedAt))}`,
      })),
      // 404 é a resposta normal para quem ainda não abriu o caixa.
      catchError((e: ApiError) => (e.status === 404 ? of(closed) : throwError(() => e))),
    );

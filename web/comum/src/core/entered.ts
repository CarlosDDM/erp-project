import { inject } from '@angular/core';
import { CanMatchFn, Router } from '@angular/router';
import { Session } from './session';

/** Sem operador escolhido, vai para a entrada. */
export const entered: CanMatchFn = () =>
  inject(Session).operator() !== null || inject(Router).parseUrl('/entrar');

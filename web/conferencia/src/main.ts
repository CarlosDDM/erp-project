import { bootstrapApplication } from '@angular/platform-browser';
import { App } from '@erp/comum/app/app';
import { appConfig } from '@erp/comum/app/app.config';
import { API_TIMEOUTS, PDV_TIMEOUTS } from './app/core/api/api';
import { routes } from './app/app.routes';

// Como no PDV, quem está em pé esperando não pode esperar minutos por uma resposta.
bootstrapApplication(
  App,
  appConfig(routes, [{ provide: API_TIMEOUTS, useValue: PDV_TIMEOUTS }]),
).catch((err) => console.error(err));

import { provideHttpClient } from '@angular/common/http';
import { ApplicationConfig, Provider, provideBrowserGlobalErrorListeners } from '@angular/core';
import {
  Routes,
  provideRouter,
  withComponentInputBinding,
  withInMemoryScrolling,
} from '@angular/router';

/** Configuração comum às duas aplicações; cada uma traz as suas rotas. */
export const appConfig = (routes: Routes, extra: Provider[] = []): ApplicationConfig => ({
  providers: [
    ...extra,
    provideBrowserGlobalErrorListeners(),
    provideHttpClient(),
    provideRouter(
      routes,
      withComponentInputBinding(),
      withInMemoryScrolling({ scrollPositionRestoration: 'top' }),
    ),
  ],
});

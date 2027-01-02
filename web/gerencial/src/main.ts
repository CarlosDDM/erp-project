import { bootstrapApplication } from '@angular/platform-browser';
import { App } from '@erp/comum/app/app';
import { appConfig } from '@erp/comum/app/app.config';
import { routes } from './app/app.routes';

bootstrapApplication(App, appConfig(routes)).catch((err) => console.error(err));

import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { Session } from '@erp/comum/core/session';
import { routes } from './app.routes';

describe('sem operador escolhido, vai para a entrada', () => {
  it.each(['/', '/nota/1'])('%s', async (url) => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter(routes)],
    });
    TestBed.inject(Session).leave();

    const harness = await RouterTestingHarness.create();
    await harness.navigateByUrl(url).catch(() => null);

    expect(TestBed.inject(Router).url).toBe('/entrar');
  });
});

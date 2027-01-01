import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Lookups } from './lookups';

const row = (id: number) => ({ id, name: `Loja ${id}` });

/** Responde uma página de um cadastro com `total` registros, como a API. */
async function answer(http: HttpTestingController, page: number, total: number) {
  TestBed.tick();
  await Promise.resolve();
  const request = http.expectOne(
    (r) => r.url === 'api/Company' && (r.params.get('Page') ?? '1') === String(page),
  );
  const count = Math.min(100, total - (page - 1) * 100);
  request.flush({
    items: Array.from({ length: count }, (_, i) => row((page - 1) * 100 + i + 1)),
    page,
    pageSize: 100,
    totalCount: total,
  });
}

it('as listas de escolha trazem todas as páginas, na ordem', async () => {
  TestBed.configureTestingModule({
    providers: [provideHttpClient(), provideHttpClientTesting()],
  });
  const http = TestBed.inject(HttpTestingController);
  const companies = TestBed.runInInjectionContext(() => TestBed.inject(Lookups).companies());

  await answer(http, 1, 250);
  await answer(http, 2, 250);
  await answer(http, 3, 250);
  await new Promise((done) => setTimeout(done));
  TestBed.tick();

  expect(companies.data()).toHaveLength(250);
  expect(companies.data()!.map((c) => c.id)).toEqual(Array.from({ length: 250 }, (_, i) => i + 1));
  http.verify();
});

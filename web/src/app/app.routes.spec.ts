import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, withComponentInputBinding } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { moduleRoute, routes } from './app.routes';
import { Access } from './core/access';
import type { AppModule, ModuleId } from './core/modules';
import { Session } from './core/session';
import { MODULES } from './shell/modules';

@Component({ template: 'tela do módulo' })
class Screen {}

/** Abre um endereço como alguém que só tem acesso aos módulos informados. */
async function open(url: string, allowed: ModuleId[], operator = true) {
  const downloaded: ModuleId[] = [];
  const fake = (m: AppModule): AppModule => ({
    ...m,
    load: async () => {
      downloaded.push(m.id);
      return { default: [{ path: '**', component: Screen }] };
    },
  });
  const own = new Set(MODULES.map((m) => m.path));

  TestBed.configureTestingModule({
    providers: [
      provideHttpClient(),
      provideHttpClientTesting(),
      provideRouter(
        [
          ...MODULES.filter((m) => m.load).map((m) => moduleRoute(fake(m))),
          ...routes.filter((r) => !own.has(r.path!)),
        ],
        withComponentInputBinding(),
      ),
      { provide: Access, useValue: { can: (id: ModuleId) => allowed.includes(id) } },
    ],
  });
  const session = TestBed.inject(Session);
  if (operator) session.enter({ companyId: 1, companyName: 'Loja', userId: 1, userName: 'Ana' });
  else session.leave();

  const harness = await RouterTestingHarness.create();
  await harness.navigateByUrl(url).catch(() => null);
  return {
    downloaded,
    url: TestBed.inject((await import('@angular/router')).Router).url,
    text: harness.routeNativeElement?.parentElement?.textContent ?? '',
  };
}

describe('permissão por módulo', () => {
  it('abre o módulo permitido', async () => {
    const result = await open('/estoque/compras', ['stock']);
    expect(result).toMatchObject({ url: '/estoque/compras', downloaded: ['stock'] });
  });

  it('endereço digitado de módulo proibido cai nos módulos, sem baixar o código', async () => {
    const result = await open('/gestao/relatorios', ['pdv']);
    expect(result).toMatchObject({ url: '/inicio', downloaded: [] });
  });

  it('módulo proibido e endereço inventado se comportam igual', async () => {
    expect((await open('/nao-existe', ['pdv'])).url).toBe('/inicio');
  });

  it('a tela de módulos mostra só os permitidos', async () => {
    const { text } = await open('/inicio', ['pdv', 'sales']);
    expect(text).toContain('Vender, receber e fechar o caixa');
    expect(text).not.toContain('Produtos, fotos, categorias e bloqueios');
  });

  it('o menu do módulo mostra só as telas dele e o caminho de volta', async () => {
    const { text } = await open('/vendas', ['pdv', 'sales', 'stock']);
    expect(text).toContain('Todos os módulos');
    expect(text).toContain('Devoluções');
    expect(text).not.toContain('Estoque');
    expect(text).not.toContain('PDV');
  });

  it('sem nenhuma permissão explica o que fazer', async () => {
    expect((await open('/inicio', [])).text).toContain('Peça a liberação ao administrador');
  });

  it('sem operador vai para a entrada', async () => {
    expect((await open('/estoque', ['stock'], false)).url).toBe('/entrar');
  });
});

it('cada módulo tem identificação e endereço únicos', () => {
  expect(new Set(MODULES.map((m) => m.id)).size).toBe(MODULES.length);
  expect(new Set(MODULES.map((m) => m.path)).size).toBe(MODULES.length);
});

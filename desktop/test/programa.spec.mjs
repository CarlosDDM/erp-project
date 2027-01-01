import { expect, test } from '@playwright/test';
import { spawn } from 'node:child_process';
import { once } from 'node:events';
import { existsSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { createServer } from 'node:http';
import { join } from 'node:path';
import * as t from './app.mjs';

let running = [];
let folders = [];
const start = async (settings, folder = t.dataFolder(settings)) => {
  folders.push(folder);
  const program = await t.open(folder);
  running.push(program);
  return program;
};
const configured = (extra) => ({ endereco: t.PDV, ...extra });
const saved = (folder) => JSON.parse(readFileSync(join(folder, 'config.json'), 'utf8'));
const service = (action) => fetch(`${t.PDV}/__teste/pdv/${action}`);

// Sem loja nem operador, a entrada do PDV não tem o botão "Entrar".
test.beforeAll(() => t.store());

test.afterEach(async () => {
  for (const { app } of running) await app.close().catch(() => {});
  for (const folder of folders)
    rmSync(folder, { recursive: true, force: true, maxRetries: 10, retryDelay: 200 });
  running = [];
  folders = [];
});

test('primeira abertura: pede o endereço, recusa o errado e abre o PDV', async () => {
  const { app, page, folder } = await start();
  await expect(page.getByRole('heading', { name: 'Bem-vindo ao PDV' })).toBeVisible();
  await expect(page.getByRole('button', { name: 'Cancelar' })).toBeHidden();
  await t.shot(page, '01-primeira-abertura');
  const address = page.getByLabel('Endereço do PDV');
  const save = page.getByRole('button', { name: 'Conferir e abrir o PDV' });
  const alert = page.getByRole('alert');

  await save.click();
  await expect(alert).toContainText('Digite o endereço do PDV');
  await address.fill('isso não é um endereço');
  await save.click();
  await expect(alert).toContainText('Digite o endereço do PDV');
  await address.fill('127.0.0.1:1');
  await save.click();
  await expect(alert).toContainText('O servidor não respondeu');
  await t.shot(page, '02-endereco-errado');
  // O Gerencial responde "estou no ar", mas não é o PDV.
  await address.fill(t.GERENCIAL);
  await save.click();
  await expect(alert).toContainText('não é o do PDV');
  await t.shot(page, '03-endereco-do-gerencial');
  expect(existsSync(join(folder, 'config.json'))).toBe(false);

  await address.fill(`127.0.0.1:5289/venda`);
  await save.click();
  await expect(page.getByRole('button', { name: 'Entrar' })).toBeVisible();
  expect(page.url()).toContain(t.PDV);
  expect(saved(folder).endereco).toBe(t.PDV);
  expect(await app.evaluate(({ app }) => app.getPath('userData'))).toBe(folder);
  expect(await app.evaluate(() => globalThis.logins)).toEqual([]);
  await t.shot(page, '04-entrada-do-pdv');
});

test('servidor fora do ar: tela própria, e volta sozinho quando ele responde', async () => {
  await service('parar');
  try {
    const { page } = await start(configured());
    await expect(page.getByRole('heading', { name: 'Não foi possível abrir o PDV' })).toBeVisible();
    await expect(page.getByRole('alert')).toContainText('código 503');
    await expect(page.getByText(t.PDV)).toBeVisible();
    await t.shot(page, '05-fora-do-ar');
    await page.getByRole('button', { name: 'Tentar de novo' }).click();
    await expect(page.getByRole('button', { name: 'Tentar de novo' })).toBeEnabled();
    await expect(page.getByRole('alert')).toContainText('código 503');
    await service('iniciar');
    // Sem tocar em nada.
    await expect(page.getByRole('button', { name: 'Entrar' })).toBeVisible({ timeout: 30_000 });
  } finally {
    await service('iniciar');
  }
});

/** Um servidor mínimo que passa pela conferência, para controlar queda, volta e redirecionamento. */
async function fake(port, redirectTo) {
  const server = createServer((req, res) => {
    if (req.url === '/api/status') return res.end('Healthy');
    if (req.url === '/api/Entry')
      return res.writeHead(200, { 'content-type': 'application/json' }).end('{}');
    if (redirectTo) return res.writeHead(302, { location: redirectTo }).end();
    res.writeHead(200, { 'content-type': 'text/html; charset=utf-8' }).end('<h1>PDV falso</h1>');
  });
  server.listen(port, '127.0.0.1');
  await once(server, 'listening');
  return server;
}
const stop = (server) => {
  server.closeAllConnections();
  return new Promise((done) => server.close(done));
};

test('computador do servidor desligado: "Tentar de novo" volta quando ele liga', async () => {
  const { page } = await start({ endereco: 'http://127.0.0.1:5296' });
  await expect(page.getByRole('alert')).toContainText('O servidor não respondeu');
  const server = await fake(5296);
  try {
    await page.getByRole('button', { name: 'Tentar de novo' }).click();
    await expect(page.getByRole('heading', { name: 'PDV falso' })).toBeVisible();
  } finally {
    await stop(server);
  }
});

test('dá para trocar o endereço pela tela de fora do ar', async () => {
  const { app, page, folder } = await start({ endereco: 'http://127.0.0.1:1' });
  await expect(page.getByRole('heading', { name: 'Não foi possível abrir o PDV' })).toBeVisible();
  const opened = app.waitForEvent('window');
  await page.getByRole('button', { name: 'Configurações' }).click();
  const settings = await opened;
  await settings.getByLabel('Endereço do PDV').fill(t.PDV);
  const closed = settings.waitForEvent('close');
  await settings.getByRole('button', { name: 'Salvar' }).click();
  await closed;
  await expect(page.getByRole('button', { name: 'Entrar' })).toBeVisible();
  expect(saved(folder).endereco).toBe(t.PDV);
});

test('venda com F2 e F4 a F7, recebimento e cupom pela ponte em 80 e 58 mm', async () => {
  const who = await t.store();
  const { app, page } = await start(configured());
  await expect(page.getByRole('button', { name: 'Entrar' })).toBeVisible();
  await t.enter(page, who);
  await t.scan(page, `2*${who.barcode}`);
  await expect(t.total(page)).toHaveText('R$ 37,80');
  await t.shot(page, '06-venda');
  await page.evaluate(() => (window.marca = 'sem recarregar'));

  await t.field(page).blur();
  await expect(t.field(page)).not.toBeFocused();
  await t.key(app, 'F2');
  await expect(t.field(page)).toBeFocused();
  for (const [code, method] of [
    ['F4', 'Dinheiro'],
    ['F5', 'Pix'],
    ['F6', 'Débito'],
    ['F7', 'Crédito'],
  ]) {
    await t.key(app, code);
    const dialog = page.getByRole('dialog', { name: `Receber em ${method}` });
    await expect(dialog, code).toBeVisible();
    await dialog.getByRole('button', { name: 'Fechar janela' }).click();
    await expect(dialog).toBeHidden();
  }
  // F5 não recarregou a tela.
  expect(await page.evaluate(() => window.marca)).toBe('sem recarregar');

  await t.key(app, 'F4');
  await page.getByTestId('exato').click();
  const done = page.getByRole('dialog', { name: 'Venda concluída' });
  await expect(done.getByText('Sem valor fiscal')).toBeVisible();
  await t.shot(page, '07-venda-concluida');

  const prints = () => app.evaluate(() => globalThis.prints);
  const pages = (pdf) =>
    Buffer.from(pdf, 'base64')
      .toString('latin1')
      .match(/\/Type\s*\/Page\b/g);
  await done.getByRole('button', { name: 'Imprimir' }).click();
  await expect.poll(async () => (await prints()).length).toBe(1);
  let [print] = await prints();
  expect(print.options).toMatchObject({ silent: true, margins: { marginType: 'none' } });
  expect(print.options.deviceName).toBeUndefined();
  expect(print.options.pageSize.width).toBe(80_000);
  expect(print.options.pageSize.height).toBeGreaterThan(30_000);
  expect(pages(print.pdf)).toHaveLength(1);
  writeFileSync(join(t.SHOTS, 'cupom-80mm.pdf'), Buffer.from(print.pdf, 'base64'));

  const settings = await t.openSettings(app);
  await settings.getByLabel('Largura da bobina').selectOption('58');
  await settings.getByLabel('Impressora do cupom').selectOption('Térmica de teste');
  await t.shot(settings, '08-configuracoes');
  const closed = settings.waitForEvent('close');
  await settings.getByRole('button', { name: 'Salvar' }).click();
  await closed;
  // Mudar a impressora não recarrega a venda.
  await expect(done).toBeVisible();
  await done.getByRole('button', { name: 'Imprimir' }).click();
  await expect.poll(async () => (await prints()).length).toBe(2);
  print = (await prints())[1];
  expect(print.options.pageSize.width).toBe(58_000);
  expect(print.options.deviceName).toBe('Térmica de teste');
  expect(pages(print.pdf)).toHaveLength(1);
  writeFileSync(join(t.SHOTS, 'cupom-58mm.pdf'), Buffer.from(print.pdf, 'base64'));

  // Cupom comprido, bem maior que a janela: continua em uma página, com o comprimento dele.
  await page.evaluate(() => {
    const row = document.querySelector('.print tbody tr');
    for (let i = 0; i < 40; i++) row.parentElement.prepend(row.cloneNode(true));
  });
  await done.getByRole('button', { name: 'Imprimir' }).click();
  await expect.poll(async () => (await prints()).length).toBe(3);
  const long = (await prints())[2];
  expect(long.options.pageSize.height).toBeGreaterThan(print.options.pageSize.height * 4);
  expect(pages(long.pdf)).toHaveLength(1);
  writeFileSync(join(t.SHOTS, 'cupom-longo-58mm.pdf'), Buffer.from(long.pdf, 'base64'));

  await app.evaluate(() => (globalThis.printers = []));
  await done.getByRole('button', { name: 'Imprimir' }).click();
  await expect(page.locator('ui-toasts')).toContainText(
    'A impressora "Térmica de teste" não foi encontrada',
  );
  await t.shot(page, '09-impressora-sumiu');
  expect(await prints()).toHaveLength(3);
});

test('fechar e abrir mantém a venda em andamento, e outro endereço não mistura dados', async () => {
  const who = await t.store();
  const folder = t.dataFolder(configured());
  const first = await start(undefined, folder);
  await expect(first.page.getByRole('button', { name: 'Entrar' })).toBeVisible();
  await t.enter(first.page, who);
  await t.scan(first.page, who.barcode);
  await expect(t.total(first.page)).toHaveText('R$ 18,90');
  await t.close(first);

  const second = await start(undefined, folder);
  await expect(t.total(second.page)).toHaveText('R$ 18,90');
  await t.shot(second.page, '10-reaberto');

  // O mesmo servidor por outro nome é outra origem: nada do que foi guardado aparece.
  const change = async (address) => {
    const settings = await t.openSettings(second.app);
    await settings.getByLabel('Endereço do PDV').fill(address);
    const closed = settings.waitForEvent('close');
    await settings.getByRole('button', { name: 'Salvar' }).click();
    await closed;
  };
  await change('http://localhost:5289');
  await expect(second.page.getByRole('button', { name: 'Entrar' })).toBeVisible();
  expect(await second.page.evaluate(() => Object.keys(localStorage))).toEqual([]);
  await change(t.PDV);
  await expect(t.total(second.page)).toHaveText('R$ 18,90');
});

test('segurança: só a origem configurada, ponte mínima e permissões negadas', async () => {
  const { app, page } = await start(configured());
  await expect(page.getByRole('button', { name: 'Entrar' })).toBeVisible();
  expect(
    await page.evaluate(() => ({
      require: typeof window.require,
      process: typeof window.process,
      bridge: Object.keys(window.erpDesktop),
      local: typeof window.programa,
    })),
  ).toEqual({
    require: 'undefined',
    process: 'undefined',
    bridge: ['printReceipt'],
    local: 'undefined',
  });
  // Sem cupom na tela, o pedido é recusado com uma explicação.
  expect(await page.evaluate(() => window.erpDesktop.printReceipt())).toEqual({
    ok: false,
    message: 'Não há cupom na tela para imprimir.',
  });

  for (const url of [t.GERENCIAL, 'https://example.com/', 'erp-pdv://local/configuracao.html']) {
    await page.evaluate((url) => location.assign(url), url);
    await page.waitForTimeout(500);
    expect(page.url(), url).toContain(t.PDV);
  }
  expect(await page.evaluate((url) => window.open(url), t.GERENCIAL)).toBeNull();
  expect(app.windows()).toHaveLength(1);
  expect(
    await page.evaluate(async () => [
      await Notification.requestPermission(),
      await navigator.mediaDevices.getUserMedia({ video: true }).then(
        () => 'liberada',
        (e) => e.name,
      ),
    ]),
  ).toEqual(['denied', 'NotAllowedError']);
  const preferences = await app.evaluate(({ BrowserWindow }) =>
    BrowserWindow.getAllWindows()[0].webContents.getLastWebPreferences(),
  );
  expect(preferences).toMatchObject({
    contextIsolation: true,
    sandbox: true,
    nodeIntegration: false,
  });

  // Mesmo que outra página chegue à janela, a ponte confere a origem e recusa.
  await app.evaluate(
    ({ BrowserWindow }, url) => BrowserWindow.getAllWindows()[0].loadURL(url),
    t.GERENCIAL,
  );
  await page.waitForURL(`${t.GERENCIAL}/**`);
  await expect(page.evaluate(() => window.erpDesktop.printReceipt())).rejects.toThrow(
    'Pedido recusado',
  );
});

test('um servidor que manda para outro endereço não leva o programa junto', async () => {
  const server = await fake(5297, `${t.GERENCIAL}/`);
  try {
    const { page } = await start({ endereco: 'http://127.0.0.1:5297' });
    await expect(page.getByRole('heading', { name: 'Não foi possível abrir o PDV' })).toBeVisible();
    expect(page.url()).toContain('erp-pdv://local/');
  } finally {
    await stop(server);
  }
});

test('uma instância só: abrir de novo traz a janela que já existe', async () => {
  const { app, page, folder } = await start(configured());
  await expect(page.getByRole('button', { name: 'Entrar' })).toBeVisible();
  await app.evaluate(({ BrowserWindow }) => BrowserWindow.getAllWindows()[0].minimize());
  const other = spawn(t.ELECTRON, [t.APP, `--user-data-dir=${folder}`], { stdio: 'ignore' });
  const [code] = await once(other, 'exit');
  expect(code).toBe(0);
  await expect
    .poll(() =>
      app.evaluate(({ BrowserWindow }) => {
        const all = BrowserWindow.getAllWindows();
        return { windows: all.length, minimized: all[0].isMinimized() };
      }),
    )
    .toEqual({ windows: 1, minimized: false });
});

test('tela cheia, abrir com o Windows e atalhos do menu', async () => {
  const { app, page, folder } = await start(configured());
  await expect(page.getByRole('button', { name: 'Entrar' })).toBeVisible();
  const accelerators = await app.evaluate(({ Menu }) =>
    Menu.getApplicationMenu()
      .items.flatMap((i) => i.submenu.items)
      .map((i) => i.accelerator)
      .filter(Boolean),
  );
  expect(accelerators).toEqual([
    'Ctrl+,',
    'Ctrl+R',
    'F11',
    // Zoom, como no navegador.
    'CommandOrControl+Plus',
    'CommandOrControl+-',
    'CommandOrControl+0',
  ]);

  const fullScreen = () =>
    app.evaluate(({ BrowserWindow }) => BrowserWindow.getAllWindows()[0].isFullScreen());
  const change = async (check) => {
    const settings = await t.openSettings(app);
    await settings.getByLabel('Abrir em tela cheia').setChecked(check);
    await settings.getByLabel('Abrir junto com o Windows').setChecked(check);
    const closed = settings.waitForEvent('close');
    await settings.getByRole('button', { name: 'Salvar' }).click();
    await closed;
  };
  await change(true);
  await expect.poll(fullScreen).toBe(true);
  expect(saved(folder)).toMatchObject({ telaCheia: true, abrirComWindows: true });
  await change(false);
  await expect.poll(fullScreen).toBe(false);
  const logins = await app.evaluate(() => globalThis.logins);
  expect(logins.map((l) => [l.name, l.openAtLogin])).toEqual([
    ['ERP PDV', true],
    ['ERP PDV', false],
  ]);

  // Com o servidor fora do ar dá para mudar o resto, sem conferir o endereço de novo.
  await service('parar');
  try {
    await change(true);
    expect(saved(folder).telaCheia).toBe(true);
  } finally {
    await service('iniciar');
  }
});

// Abre o programa como está no código, sempre com uma pasta de dados temporária, e troca o que mexeria no
// computador: a impressão (vira PDF) e a inicialização do Windows (só é anotada).
import { _electron, expect } from '@playwright/test';
import { mkdirSync, mkdtempSync, writeFileSync } from 'node:fs';
import { createRequire } from 'node:module';
import { tmpdir } from 'node:os';
import { join, resolve } from 'node:path';

export const APP = resolve(import.meta.dirname, '..');
export const ELECTRON = createRequire(import.meta.url)('electron');
export const GERENCIAL = 'http://127.0.0.1:5288';
export const PDV = 'http://127.0.0.1:5289';
export const SHOTS = process.env.FOTOS ?? join(APP, 'test-results/fotos');
mkdirSync(SHOTS, { recursive: true });

export function dataFolder(settings) {
  const folder = mkdtempSync(join(tmpdir(), 'erp-pdv-dados-'));
  if (settings) writeFileSync(join(folder, 'config.json'), JSON.stringify(settings));
  return folder;
}

export async function open(folder) {
  const app = await _electron.launch({
    executablePath: ELECTRON,
    args: [APP, `--user-data-dir=${folder}`],
  });
  const page = await app.firstWindow();
  await app.evaluate(({ app, BrowserWindow }, shots) => {
    globalThis.logins = [];
    app.setLoginItemSettings = (options) => globalThis.logins.push(options);
    globalThis.prints = [];
    globalThis.printers = [{ name: 'Térmica de teste', displayName: 'Térmica de teste' }];
    const contents = BrowserWindow.getAllWindows()[0].webContents;
    contents.getPrintersAsync = async () => globalThis.printers;
    contents.print = async (options, done) => {
      const inches = (microns) => microns / 25_400;
      const pdf = await contents.printToPDF({
        printBackground: options.printBackground,
        margins: { top: 0, bottom: 0, left: 0, right: 0 },
        pageSize: {
          width: inches(options.pageSize.width),
          height: inches(options.pageSize.height),
        },
      });
      globalThis.prints.push({ options, pdf: pdf.toString('base64') });
      done(true, '');
    };
  }, SHOTS);
  return { app, page, folder };
}

/** Fecha como quem clica no X. */
export async function close({ app }) {
  const closed = app.waitForEvent('close');
  await app.evaluate(
    ({ BrowserWindow }) =>
      BrowserWindow.getAllWindows().at(-1).getParentWindow()?.close() ??
      BrowserWindow.getAllWindows()[0].close(),
  );
  await closed;
}

export const shot = (page, name) => page.screenshot({ path: join(SHOTS, `${name}.png`) });

export async function menu(app, label) {
  await app.evaluate(({ Menu }, label) => {
    Menu.getApplicationMenu()
      .items.flatMap((i) => i.submenu.items)
      .find((i) => i.label === label)
      .click();
  }, label);
}

export async function openSettings(app) {
  const opened = app.waitForEvent('window');
  await menu(app, 'Configurações…');
  const page = await opened;
  await expect(page.getByLabel('Endereço do PDV')).toHaveValue(/http/);
  return page;
}

/** Uma tecla como o Windows entrega: passa pelos atalhos do programa antes de chegar à página. */
export const key = (app, keyCode) =>
  app.evaluate(({ BrowserWindow }, keyCode) => {
    const contents = BrowserWindow.getAllWindows()[0].webContents;
    contents.sendInputEvent({ type: 'keyDown', keyCode });
    contents.sendInputEvent({ type: 'keyUp', keyCode });
  }, keyCode);

let sequence = 0;
async function send(base, path, data) {
  const response = await fetch(`${base}/api/${path}`, {
    method: data ? 'POST' : 'GET',
    headers: data && { 'content-type': 'application/json' },
    body: data && JSON.stringify(data),
  });
  const text = await response.text();
  if (!response.ok) throw new Error(`${path}: ${response.status} ${text}`);
  return text ? JSON.parse(text) : undefined;
}

/** Uma loja, um operador, um caixa aberto e um produto com estoque, cadastrados pela API. */
export async function store() {
  const code = `${Date.now() % 1e9}${sequence++}`;
  const companyName = `Loja ${code}`;
  const userName = `Operador ${code}`;
  const company = await send(GERENCIAL, 'company', { name: companyName, type: 'Matriz' });
  const role = await send(GERENCIAL, 'role', { type: `Perfil ${code}` });
  const user = await send(GERENCIAL, 'user', {
    name: userName,
    login: `op${code}`,
    password: 'senha-de-teste',
    companies: [{ companyId: company.id, roleId: role.id }],
  });
  const barcode = String(1e12 + Math.floor(Math.random() * 8e12));
  const product = await send(GERENCIAL, 'product', {
    name: `Café torrado e moído tradicional ${code}`,
    barcode,
    type: 'Unit',
  });
  await send(GERENCIAL, 'sellingprice', { productId: product.id, price: 18.9 });
  await send(GERENCIAL, 'stock/adjustments', {
    companyId: company.id,
    productId: product.id,
    userId: user.id,
    quantity: 50,
    reason: 'Contagem',
    unitCost: null,
  });
  await send(PDV, 'cashsession/open', {
    companyId: company.id,
    userId: user.id,
    openingAmount: 100,
  });
  return { companyId: company.id, companyName, userId: user.id, userName, barcode };
}

export const field = (page) => page.getByRole('combobox', { name: 'Produto' });
export const total = (page) => page.locator('app-ticket').getByTestId('total');

export async function enter(page, who) {
  const { companyId, companyName, userId, userName } = who;
  await page.evaluate(
    (operator) => localStorage.setItem('erp.operador', JSON.stringify(operator)),
    { companyId, companyName, userId, userName },
  );
  await page.goto(`${new URL(page.url()).origin}/`);
  await expect(field(page)).toBeFocused();
}

export async function scan(page, text) {
  await field(page).fill(text);
  await field(page).press('Enter');
}

import { APIRequestContext, Page, expect, test as base } from '@playwright/test';
import { randomUUID } from 'node:crypto';
import { writeFile } from 'node:fs/promises';

export interface Store {
  companyId: number;
  companyName: string;
  userId: number;
  userName: string;
  roleId: number;
  code: string;
}
export interface Receipt {
  id: number;
  version: number;
  status: string;
  total: number;
}
export interface Item {
  id: number;
  name: string;
  barcode: string;
}

/** O PDV é outro site. O Gerencial é o endereço padrão (baseURL) dos testes. */
export const PDV = 'http://127.0.0.1:5199';
/** A Conferência é o terceiro site. */
export const CONFERENCIA = 'http://127.0.0.1:5200';

let sequence = 0;
/** Cada teste cria a própria loja e os próprios produtos, para rodarem juntos sem se atrapalhar. */
const unique = (): string => `${Date.now() % 1e9}${process.pid % 1000}${sequence++}`;

/** CNPJ válido e praticamente único, para os fornecedores dos testes. */
export function cnpj(): string {
  const digits = String(Math.floor(Math.random() * 1e8)).padStart(8, '0') + '0001';
  const check = (base: string) => {
    let weight = base.length - 7;
    const sum = [...base].reduce((total, d) => {
      total += Number(d) * weight;
      weight = weight === 2 ? 9 : weight - 1;
      return total;
    }, 0);
    return sum % 11 < 2 ? 0 : 11 - (sum % 11);
  };
  const first = digits + check(digits);
  return first + check(first);
}

export class Erp {
  constructor(private readonly request: APIRequestContext) {}

  async send<T = { id: number }>(
    method: 'post' | 'put' | 'patch' | 'get',
    path: string,
    data?: object,
  ): Promise<T> {
    // Vender e abrir o caixa são do PDV; o resto os testes pedem ao Gerencial.
    const sale =
      method !== 'get' && /^(order$|order\/\d+\/(items|checkout)|cashsession\/)/.test(path);
    // A contagem é do serviço de Conferência.
    const site = sale ? PDV : path.startsWith('counting') ? CONFERENCIA : '';
    const response = await this.request[method](`${site}/api/${path}`, {
      data,
    });
    expect(
      response.ok(),
      `${method} ${path}: ${response.status()} ${await response.text()}`,
    ).toBeTruthy();
    return (response.status() === 204 ? undefined : await response.json()) as T;
  }

  async store(): Promise<Store> {
    const code = unique();
    const companyName = `Loja ${code}`,
      userName = `Operador ${code}`;
    const company = await this.send('post', 'company', { name: companyName, type: 'Matriz' });
    const role = await this.send('post', 'role', { type: `Perfil ${code}` });
    const user = await this.send('post', 'user', {
      name: userName,
      login: `op${code}`,
      password: 'senha-de-teste',
      companies: [{ companyId: company.id, roleId: role.id }],
    });
    return { companyId: company.id, companyName, userId: user.id, userName, roleId: role.id, code };
  }

  async product(
    store: Store,
    name: string,
    options: { price?: number; stock?: number; cost?: number; type?: 'Unit' | 'Kg' } = {},
  ): Promise<Item> {
    const barcode = String(1e12 + Math.floor(Math.random() * 8e12));
    const item = { name: `${name} ${store.code}`, barcode };
    const { id } = await this.send('post', 'product', { ...item, type: options.type ?? 'Unit' });
    if (options.price)
      await this.send('post', 'sellingprice', { productId: id, price: options.price });
    if (options.stock)
      await this.send('post', 'stock/adjustments', {
        companyId: store.companyId,
        productId: id,
        userId: store.userId,
        quantity: options.stock,
        reason: 'Contagem',
        unitCost: options.cost ?? null,
      });
    return { id, ...item };
  }

  supplier(name: string): Promise<{ id: number }> {
    return this.send('post', 'supplier', {
      name,
      cnpj: cnpj(),
      phone: '11999998888',
      email: 'contato@exemplo.com',
    });
  }

  /** Lança uma nota em rascunho. */
  receipt(
    store: Store,
    supplierId: number,
    items: { productId: number; quantity: number; unitPrice: number; packagingId?: number }[],
    note: { number?: string; freight?: number; discount?: number } = {},
  ): Promise<Receipt> {
    return this.send('post', 'receipt', {
      clientId: randomUUID(),
      companyId: store.companyId,
      supplierId,
      userId: store.userId,
      number: note.number ?? null,
      series: '1',
      freight: note.freight ?? 0,
      discount: note.discount ?? 0,
      addedTaxes: 0,
      recoverableTaxes: 0,
      items,
    });
  }

  /** As ações da nota: mandar conferir, concluir e as outras. */
  act(store: Store, receipt: Receipt, action: string, extra: object = {}): Promise<Receipt> {
    return this.send('post', `receipt/${receipt.id}/${action}`, {
      userId: store.userId,
      version: receipt.version,
      ...extra,
    });
  }

  /** Uma leitura na Conferência, com identificação própria. */
  read(store: Store, receiptId: number, body: object, round = 1): Promise<unknown> {
    return this.send('post', `counting/${receiptId}/reads`, {
      id: randomUUID(),
      round,
      userId: store.userId,
      ...body,
    });
  }

  async finish(store: Store, receiptId: number, round = 1): Promise<void> {
    await this.send('post', `counting/${receiptId}/finish`, { round, userId: store.userId });
  }

  /** A loja passa a concluir sem conferência; só vale para ela. */
  withoutCount = (store: Store) =>
    this.send('put', `options/${store.companyId}`, { checkGoods: false });

  async stock(store: { companyId: number }, item: Item): Promise<number> {
    const page = await this.send<{ items: { quantity: number }[] }>(
      'get',
      `stock?companyId=${store.companyId}&productId=${item.id}`,
    );
    return page.items[0]?.quantity ?? 0;
  }

  /** A exceção da loja; os testes não mexem na opção geral, que vale para todas. */
  options = (s: Store, askOpeningCash: boolean | null, countCashOnClose: boolean | null) =>
    this.send('put', `options/${s.companyId}`, { askOpeningCash, countCashOnClose });

  openRegister = (s: Store, openingAmount = 100): Promise<{ id: number }> =>
    this.send('post', 'cashsession/open', {
      companyId: s.companyId,
      userId: s.userId,
      openingAmount,
    });

  async sale(s: Store, item: Item, quantity: number): Promise<{ id: number; amount: number }> {
    const order = await this.send<{ id: number; amount: number }>('post', 'order', {
      companyId: s.companyId,
      userId: s.userId,
      items: [{ productId: item.id, quantity }],
    });
    await this.send('post', `order/${order.id}/checkout`, {
      payments: [{ method: 'Cash', amount: order.amount }],
    });
    return order;
  }
}

export async function enter(page: Page, store: Store, path: string): Promise<void> {
  const { companyId, companyName, userId, userName } = store;
  await page.addInitScript(
    (operator) => localStorage.setItem('erp.operador', JSON.stringify(operator)),
    { companyId, companyName, userId, userName },
  );
  await page.goto(path);
}

export const toast = (page: Page, text: string | RegExp) =>
  expect(page.locator('ui-toasts').getByText(text)).toBeVisible();

/** Todo teste falha se a tela registrar um erro no console. Respostas 4xx esperadas não contam. */
export const test = base.extend<{ erp: Erp; clean: void; evidence: void }>({
  erp: async ({ request }, use) => use(new Erp(request)),
  // Quando um teste falha, guarda em test-results o que os serviços registraram e o que ficou sem resposta.
  evidence: [
    async ({ request }, use, testInfo) => {
      await use();
      if (testInfo.status === testInfo.expectedStatus) return;
      const log = await request
        .get('/__teste/log', { timeout: 5_000 })
        .then((r) => r.text())
        .catch((e: Error) => `O servidor de teste não respondeu: ${e.message}`);
      const path = testInfo.outputPath('servicos.log');
      await writeFile(path, log);
      await testInfo.attach('servicos.log', { path, contentType: 'text/plain' });
    },
    { auto: true },
  ],
  clean: [
    async ({ page }, use) => {
      const errors: string[] = [];
      page.on('pageerror', (e) => errors.push(e.message));
      page.on('console', (m) => {
        if (m.type() === 'error' && !m.text().startsWith('Failed to load resource'))
          errors.push(m.text());
      });
      page.on('response', (r) => {
        if (r.status() >= 500) errors.push(`${r.status()} ${r.url()}`);
      });
      await use();
      expect(errors).toEqual([]);
    },
    { auto: true },
  ],
});
export { expect };

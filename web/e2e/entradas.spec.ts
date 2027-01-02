import type { APIRequestContext, Page } from '@playwright/test';
import { randomUUID } from 'node:crypto';
import { CONFERENCIA, Erp, Item, Store, enter, expect, test, toast } from './base';

/** Uma loja com fornecedor e uma nota de dois produtos; o primeiro também em fardo. */
async function setup(erp: Erp) {
  const store = await erp.store();
  const name = `Boa Vista ${store.code}`;
  const supplier = await erp.supplier(name);
  const arroz = await erp.product(store, 'Arroz', { price: 30 });
  const sabao = await erp.product(store, 'Sabao', { price: 12 });
  const packBarcode = `1${arroz.barcode}`.slice(0, 14);
  const pack = await erp.send('post', `product/${arroz.id}/packagings`, {
    name: 'Fardo',
    units: 6,
    barcode: packBarcode,
  });
  return {
    store,
    supplier: { id: supplier.id, name },
    arroz,
    sabao,
    pack: { id: pack.id, barcode: packBarcode },
  };
}

type Data = Awaited<ReturnType<typeof setup>>;

const note = (erp: Erp, d: Data, number = '4512', freight = 0) =>
  erp.receipt(
    d.store,
    d.supplier.id,
    [
      { productId: d.arroz.id, quantity: 4, unitPrice: 132, packagingId: d.pack.id },
      { productId: d.sabao.id, quantity: 30, unitPrice: 9 },
    ],
    { number, freight },
  );

const count = (page: Page) => page.getByTestId('contado');
const field = (page: Page) => page.getByLabel('Código ou nome do produto');

/** O leitor: digita onde o foco estiver e aperta Enter. */
async function scan(page: Page, code: string): Promise<void> {
  await page.keyboard.type(code);
  await page.keyboard.press('Enter');
}

const counted = async (erp: Erp, d: Data, receipt: number, item: Item) => {
  const note = await erp.send<{ items: { productId: number; counted: number }[] }>(
    'get',
    `counting/${receipt}`,
  );
  return note.items.find((i) => i.productId === item.id)?.counted ?? 0;
};

const cost = async (request: APIRequestContext, store: Store, item: Item) => {
  const page = await (
    await request.get(`/api/pricing?companyId=${store.companyId}&search=${item.barcode}`)
  ).json();
  return (page as { items: { netCost: number | null }[] }).items[0]?.netCost;
};

test('lançar, conferir no celular, resolver, concluir e estornar', async ({ page, erp }) => {
  const d = await setup(erp);
  await enter(page, d.store, '/estoque/entradas');
  await page.getByRole('link', { name: 'Nova entrada' }).click();
  // A lista também tem um campo Fornecedor: espera o formulário abrir.
  await expect(page.getByRole('heading', { name: 'Nova entrada' })).toBeVisible();

  await page.getByRole('combobox', { name: 'Fornecedor' }).fill(d.supplier.name);
  await page.getByRole('option', { name: d.supplier.name }).click();
  await page.getByLabel('Número da nota').fill('004512');
  await page.getByLabel('Série').fill('1');
  const search = page.getByRole('combobox', { name: 'Produto da nota' });
  await search.fill(d.pack.barcode);
  await search.press('Enter');
  await page.getByTestId('qtd-0').fill('4');
  await page.getByTestId('preco-0').fill('132');
  await search.fill(d.sabao.barcode);
  await search.press('Enter');
  await page.getByTestId('qtd-1').fill('30');
  await page.getByTestId('preco-1').fill('9');
  await page.getByTestId('frete').fill('9000');

  // O frete é dividido pelo valor: 528 de 798 ficam com 59,55 dos 90.
  await expect(page.getByRole('row', { name: /Arroz/ })).toContainText('R$ 24,48');
  await expect(page.getByRole('row', { name: /Arroz/ })).toContainText('24 un.');
  await expect(page.getByText('R$ 888,00')).toBeVisible();
  await page.getByRole('button', { name: 'Mandar conferir' }).click();
  await toast(page, 'Nota mandada para conferência.');
  await expect(page.getByRole('heading', { name: 'Nota 4512' })).toBeVisible();
  await expect(page.getByText('Aguardando a contagem.')).toBeVisible();
  const url = page.url();
  expect(await erp.stock(d.store, d.arroz)).toBe(0);

  // Na Conferência, em um celular.
  await page.setViewportSize({ width: 390, height: 844 });
  await enter(page, d.store, `${CONFERENCIA}/`);
  await page.getByRole('link', { name: new RegExp(d.supplier.name) }).click();
  await expect(field(page)).toBeFocused();
  // Sem tocar em nada, o teclado do aparelho não abre.
  await expect(field(page)).toHaveAttribute('inputmode', 'none');
  await expect(page.getByText('Passe o primeiro produto.')).toBeVisible();

  await scan(page, d.pack.barcode);
  await expect(count(page)).toHaveText('6');
  await expect(page.getByText('Lido agora: 1 fardo com 6')).toBeVisible();
  for (let i = 0; i < 3; i++) await scan(page, d.pack.barcode);
  await expect(count(page)).toHaveText('24');

  // Depois de um toque em botão, a leitura seguinte continua caindo no campo.
  await page.getByRole('button', { name: 'Tirar um' }).click();
  await expect(count(page)).toHaveText('23');
  await page.getByRole('button', { name: 'Somar um' }).click();
  await expect(count(page)).toHaveText('24');
  await expect(field(page)).toBeFocused();

  await scan(page, d.sabao.barcode);
  await expect(count(page)).toHaveText('1');
  await count(page).click();
  await page.getByTestId('quantidade').fill('27');
  await page.getByRole('button', { name: 'Guardar' }).click();
  await expect(count(page)).toHaveText('27');
  await page.getByRole('button', { name: 'Avariado' }).click();
  await page.getByTestId('quantidade').fill('2');
  await page.getByRole('button', { name: 'Guardar' }).click();
  await expect(page.getByRole('button', { name: 'Avariado (2)' })).toBeVisible();
  await page.getByRole('button', { name: 'Observação' }).click();
  await page.getByRole('dialog').getByRole('textbox').fill('duas caixas furadas');
  await page.getByRole('button', { name: 'Guardar' }).click();
  await expect(page.locator('p.remark')).toHaveText('duas caixas furadas');

  await expect(field(page)).toBeFocused();
  await scan(page, '7000000000001');
  await expect(page.getByRole('heading', { name: 'Código desconhecido' })).toBeVisible();

  // Manual, pelo nome: um produto que não está na nota.
  const extra = await erp.product(d.store, 'Detergente');
  await field(page).fill(extra.name);
  await field(page).press('Enter');
  await page.getByRole('button', { name: extra.name }).click();
  await page.getByTestId('quantidade').fill('12');
  await page.getByRole('button', { name: 'Guardar' }).click();
  await expect(count(page)).toHaveText('12');
  await expect(page.getByText('4 produtos')).toBeVisible();

  await page.getByRole('button', { name: 'Finalizar contagem' }).click();
  await page.getByRole('dialog').getByRole('button', { name: 'Finalizar contagem' }).click();
  await toast(page, 'Contagem finalizada.');
  await expect(page.getByText('Nenhuma nota esperando conferência.')).toBeVisible();
  expect(await erp.stock(d.store, d.arroz)).toBe(0);

  // De volta ao Gerencial.
  await page.setViewportSize({ width: 1280, height: 800 });
  await page.goto(url);
  await expect(page.getByText('3 produtos não bateram.')).toBeVisible();
  await expect(page.getByRole('button', { name: 'Concluir entrada' })).toBeDisabled();
  const row = (name: string) =>
    page.getByRole('table', { name: 'Nota e contagem' }).getByRole('row', { name });
  await expect(row(d.arroz.name)).toContainText('Conferido');
  await expect(row(d.sabao.name)).toContainText('Faltam 3');
  await expect(row(d.sabao.name)).toContainText('2 avariados');
  // Cinco sem condição de uso, a 9,00 cada: o frete não se cobra.
  await expect(page.getByTestId('cobrar')).toHaveText('R$ 45,00');

  await row(d.sabao.name).getByRole('button', { name: 'Aceitar 25' }).click();
  const dialog = page.getByRole('dialog');
  await expect(dialog.getByRole('button', { name: 'Aceitar' })).toBeDisabled();
  await dialog.getByRole('textbox', { name: 'Motivo' }).fill('Motorista avisado');
  await dialog.getByRole('button', { name: 'Aceitar' }).click();
  await expect(row(d.sabao.name)).toContainText('Aceito 25');
  await row(extra.name).getByRole('button', { name: 'Dar entrada' }).click();
  await dialog.getByTestId('custo').fill('1,5');
  await dialog.getByRole('button', { name: 'Dar entrada' }).click();
  await expect(row(extra.name)).toContainText('Entrada de 12');
  await row('7000000000001').getByRole('button', { name: 'Devolver' }).click();
  await dialog.getByRole('button', { name: 'Devolver' }).click();
  await expect(page.getByText('Tudo resolvido: pode concluir.')).toBeVisible();

  await page.getByRole('button', { name: 'Concluir entrada' }).click();
  await dialog.getByRole('button', { name: 'Concluir entrada' }).click();
  await toast(page, 'Entrada concluída.');
  expect(await erp.stock(d.store, d.arroz)).toBe(24);
  expect(await erp.stock(d.store, d.sabao)).toBe(25);
  expect(await erp.stock(d.store, extra)).toBe(12);
  expect(await cost(page.request, d.store, extra)).toBe(1.5);

  // O histórico diz quem fez cada passo.
  const history = page.locator('ui-panel', { hasText: 'Histórico' });
  for (const step of [
    'Lançada',
    'Mandada conferir',
    'Contagem finalizada',
    'Diferença resolvida',
    'Concluída',
  ])
    await expect(history.getByText(step, { exact: true }).first()).toBeVisible();
  await expect(history).toContainText(`por ${d.store.userName}`);
  await expect(history).toContainText('Motorista avisado');

  await page.getByRole('button', { name: 'Estornar' }).click();
  await dialog.getByRole('textbox', { name: 'Motivo do estorno' }).fill('Nota errada');
  await dialog.getByRole('button', { name: 'Estornar' }).click();
  await toast(page, 'Entrada estornada.');
  await expect(history).toContainText('Nota errada');
  expect(await erp.stock(d.store, d.arroz)).toBe(0);
  expect(await erp.stock(d.store, extra)).toBe(0);
  await page.goto('/estoque');
});

test('estorno sem saldo é recusado, e o número repetido também', async ({ page, erp, request }) => {
  const d = await setup(erp);
  await erp.withoutCount(d.store);
  const receipt = await note(erp, d);

  const again = await request.post('/api/receipt', {
    data: {
      clientId: randomUUID(),
      companyId: d.store.companyId,
      supplierId: d.supplier.id,
      userId: d.store.userId,
      number: '0004512',
      series: '1',
      items: [],
    },
  });
  expect(again.status()).toBe(409);

  await erp.act(d.store, receipt, 'complete');
  await erp.send('post', 'stock/adjustments', {
    companyId: d.store.companyId,
    productId: d.sabao.id,
    userId: d.store.userId,
    quantity: -1,
    reason: 'Quebra',
  });
  await enter(page, d.store, `/estoque/entradas/${receipt.id}`);
  await page.getByRole('button', { name: 'Estornar' }).click();
  await page.getByRole('textbox', { name: 'Motivo do estorno' }).fill('Engano');
  await page.getByRole('dialog').getByRole('button', { name: 'Estornar' }).click();
  await toast(page, new RegExp(`'${d.sabao.name}' tem 29 e a nota deu entrada em 30`));
  expect(await erp.stock(d.store, d.arroz)).toBe(24);
  await expect(page.getByRole('button', { name: 'Estornar' })).toBeVisible();
});

test('a conferência não revela nada do que a nota espera', async ({ erp, request }) => {
  const d = await setup(erp);
  const outside = await erp.product(d.store, 'Fora', { price: 5 });
  // Valores que só a nota tem: nenhum pode aparecer em resposta da conferência.
  const receipt = await erp.receipt(
    d.store,
    d.supplier.id,
    [{ productId: d.arroz.id, quantity: 9173, unitPrice: 6133.77 }],
    { number: '1', freight: 4111.19 },
  );
  await erp.act(d.store, receipt, 'send');

  const bodies: string[] = [];
  const call = async (path: string, data?: object) => {
    const url = `${CONFERENCIA}/api/${path}`;
    const response = await (data ? request.post(url, { data }) : request.get(url));
    const text = await response.text();
    bodies.push(text);
    return { status: response.status(), text };
  };
  const read = (body: object) =>
    call(`counting/${receipt.id}/reads`, {
      id: randomUUID(),
      round: 1,
      userId: d.store.userId,
      ...body,
    });

  await call('entry');
  await call(`counting?companyId=${d.store.companyId}`);
  await call(`counting/${receipt.id}`);
  await call(`counting/products?search=${encodeURIComponent(d.store.code)}`);
  const inNote = await read({ code: d.arroz.barcode });
  const notInNote = await read({ code: outside.barcode });
  await read({ code: '7000000000002' });
  await read({ productId: d.arroz.id, quantity: -5 });
  await read({ productId: d.arroz.id, damaged: 5 });
  await read({ productId: d.arroz.id, quantity: 2, expectedTotal: 50 });
  await call(`counting/${receipt.id}`);
  await call(`counting/${receipt.id}/finish`, { round: 1, userId: d.store.userId });
  await call(`counting/${receipt.id}`);
  await read({ code: d.arroz.barcode });
  await call(`counting?companyId=${d.store.companyId}`);

  // Produto da nota e produto de fora respondem igual, salvo o que identifica cada um.
  const shape = (text: string) => {
    const { item, ...rest } = JSON.parse(text) as { item: Record<string, unknown> };
    const { productId: _, name: _n, lastReadAt: _t, ...same } = item;
    return { ...rest, item: same };
  };
  expect([inNote.status, notInNote.status]).toEqual([200, 200]);
  expect(shape(inNote.text)).toEqual(shape(notInNote.text));

  const keys = new Set<string>();
  const walk = (value: unknown): void => {
    if (Array.isArray(value)) value.forEach(walk);
    else if (value && typeof value === 'object')
      for (const [key, inner] of Object.entries(value)) {
        keys.add(key);
        walk(inner);
      }
  };
  // Nas recusas, "status" é o código HTTP.
  for (const text of bodies.filter(Boolean)) {
    const body = JSON.parse(text) as { message?: string };
    if (!body.message) walk(body);
  }
  expect(keys.size).toBeGreaterThan(10);
  for (const key of keys)
    expect(key).not.toMatch(
      /expected|price|cost|total|amount|diff|diverg|missing|charge|freight|discount|tax|quantity|status|version/i,
    );
  for (const text of bodies) expect(text).not.toMatch(/9173|55038|6133|4111/);
});

test('reenvio não soma duas vezes, duas pessoas somam, e concluir em dobro dá uma entrada', async ({
  erp,
  request,
}) => {
  const d = await setup(erp);
  const other = await erp.send('post', 'user', {
    name: `Segunda ${d.store.code}`,
    login: `se${d.store.code}`,
    password: 'senha-de-teste',
    companies: [{ companyId: d.store.companyId, roleId: d.store.roleId }],
  });
  const receipt = await note(erp, d);
  await erp.act(d.store, receipt, 'send');
  const send = (id: string, userId: number) =>
    request.post(`${CONFERENCIA}/api/counting/${receipt.id}/reads`, {
      data: { id, round: 1, userId, code: d.sabao.barcode },
    });

  const same = randomUUID();
  const repeated = await Promise.all(Array.from({ length: 8 }, () => send(same, d.store.userId)));
  expect(repeated.map((r) => r.status())).toEqual(Array(8).fill(200));
  expect(await counted(erp, d, receipt.id, d.sabao)).toBe(1);

  const two = await Promise.all(
    Array.from({ length: 29 }, (_, i) => send(randomUUID(), i % 2 ? other.id : d.store.userId)),
  );
  expect(two.map((r) => r.status())).toEqual(Array(29).fill(200));
  expect(await counted(erp, d, receipt.id, d.sabao)).toBe(30);
  await erp.read(d.store, receipt.id, { productId: d.arroz.id, quantity: 24 });
  await Promise.all([erp.finish(d.store, receipt.id), erp.finish(d.store, receipt.id)]);

  const detail = await erp.send<{ status: string; version: number; countedBy: string[] }>(
    'get',
    `receipt/${receipt.id}`,
  );
  expect(detail.status).toBe('Counted');
  expect(detail.countedBy).toHaveLength(2);
  const answers = await Promise.all(
    Array.from({ length: 5 }, () =>
      request.post(`/api/receipt/${receipt.id}/complete`, {
        data: { userId: d.store.userId, version: detail.version },
      }),
    ),
  );
  expect(answers.map((a) => a.status()).sort()).toEqual([200, 409, 409, 409, 409]);
  expect(await erp.stock(d.store, d.sabao)).toBe(30);
  expect(await erp.stock(d.store, d.arroz)).toBe(24);
});

test('sem conexão, e com o servidor gravando sem responder, a contagem não se perde nem dobra', async ({
  page,
  erp,
}) => {
  const d = await setup(erp);
  const receipt = await note(erp, d);
  await erp.act(d.store, receipt, 'send');
  await page.setViewportSize({ width: 390, height: 844 });
  await enter(page, d.store, `${CONFERENCIA}/nota/${receipt.id}`);
  await expect(field(page)).toBeFocused();

  let mode: 'down' | 'mute' | 'up' = 'down';
  await page.route('**/api/Counting/*/reads', async (route) => {
    if (mode === 'down') return route.abort();
    const answer = await route.fetch();
    // Grava e a resposta não chega.
    if (mode === 'mute') return route.abort();
    return route.fulfill({ response: answer });
  });

  for (let i = 0; i < 5; i++) await scan(page, d.sabao.barcode);
  await expect(page.getByText(/Sem conexão: 5 leitura/)).toBeVisible();
  await expect(page.getByRole('button', { name: 'Finalizar contagem' })).toBeDisabled();
  expect(await counted(erp, d, receipt.id, d.sabao)).toBe(0);

  // Fechar e abrir a tela não perde o que está guardado.
  await page.reload();
  await expect(page.getByText(/5 leitura/)).toBeVisible();

  mode = 'mute';
  await page.getByRole('button', { name: 'Tentar agora' }).click();
  await expect.poll(() => counted(erp, d, receipt.id, d.sabao)).toBe(1);

  mode = 'up';
  await page.getByRole('button', { name: 'Tentar agora' }).click();
  await expect(page.getByText(/leitura\(s\)/)).toHaveCount(0, { timeout: 20_000 });
  await expect(count(page)).toHaveText('5');
  expect(await counted(erp, d, receipt.id, d.sabao)).toBe(5);

  // Outra pessoa finaliza: o que for lido depois é avisado, e não some em silêncio.
  await erp.finish(d.store, receipt.id);
  await scan(page, d.sabao.barcode);
  await expect(page.getByRole('alert').first()).toContainText(
    'A contagem desta nota já foi finalizada.',
  );
});

test('pedir nova contagem volta para a Conferência do zero e guarda a anterior', async ({
  page,
  erp,
}) => {
  const d = await setup(erp);
  const receipt = await note(erp, d);
  await erp.act(d.store, receipt, 'send');
  await erp.read(d.store, receipt.id, { productId: d.sabao.id, quantity: 7 });
  await erp.finish(d.store, receipt.id);

  await enter(page, d.store, '/inicio');
  await page.getByRole('link', { name: 'Resolver' }).click();
  await expect(page).toHaveURL(new RegExp(`/estoque/entradas/${receipt.id}$`));
  await page.getByRole('button', { name: 'Pedir nova contagem' }).click();
  await page.getByRole('dialog').getByRole('button', { name: 'Pedir nova contagem' }).click();
  await toast(page, 'A nota voltou para contagem.');
  await expect(page.getByText(`1ª contagem: ${d.sabao.name} 7.`)).toBeVisible();

  await enter(page, d.store, `${CONFERENCIA}/`);
  const link = page.getByRole('link', { name: new RegExp(d.supplier.name) });
  await expect(link).toContainText('Contar de novo');
  await link.click();
  await expect(page.getByText('Passe o primeiro produto.')).toBeVisible();

  await page.goto(`/estoque/entradas/${receipt.id}`);
  await page.getByRole('button', { name: 'Cancelar nota' }).click();
  await page.getByRole('textbox', { name: 'Motivo' }).fill('Fornecedor recolheu');
  await page.getByRole('dialog').getByRole('button', { name: 'Cancelar nota' }).click();
  await toast(page, 'Nota cancelada.');
  expect(await erp.stock(d.store, d.sabao)).toBe(0);
});

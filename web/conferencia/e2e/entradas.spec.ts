import { randomUUID } from 'node:crypto';
import { CONFERENCIA, enter, expect, test } from '../../../tests/e2e/base';
import { setup, note, count, field, scan, counted } from '../../../tests/e2e/helpers/entradas';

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

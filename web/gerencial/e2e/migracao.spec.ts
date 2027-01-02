import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { expect, test } from '../../../tests/e2e/base';

/**
 * `antigo` é um banco semeado com o esquema anterior às embalagens (tests/e2e/migracao/antigo.sql) e só então migrado.
 * `antes.json` é o que a versão anterior respondia sobre as mesmas linhas.
 */
const before = JSON.parse(
  readFileSync(join(__dirname, '../../../tests/e2e/migracao/antes.json'), 'utf8'),
) as Record<string, unknown>;

test('vendas anteriores à migration mantêm os números nos relatórios e nos detalhes', async ({
  request,
  baseURL,
}) => {
  const url = new URL(baseURL!);
  url.port = String(Number(url.port) + 14);
  expect((await request.get('/__teste/antigo/iniciar', { timeout: 60_000 })).status()).toBe(204);

  try {
    for (const [path, expected] of Object.entries(before)) {
      const response = await request.get(`${url.origin}/api/${path}`);
      expect(response.status(), path).toBe(200);
      // Campos novos podem aparecer; os que havia têm que vir iguais.
      expect(await response.json(), path).toMatchObject(expected as object);
    }

    // E as linhas antigas viraram vendas avulsas, que continuam recebendo devolução pela mesma conta.
    const sale = (await (await request.get(`${url.origin}/api/order/2`)).json()) as {
      items: { packagingId: number | null; packageUnits: number; total: number }[];
    };
    expect(sale.items).toMatchObject([{ packagingId: null, packageUnits: 1, total: 100 }]);
  } finally {
    await request.get('/__teste/antigo/parar');
  }
});

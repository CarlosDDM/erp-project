import { PDV, expect, test } from './base';
import { many } from './helpers/listas';

// Nenhuma lista de escolha pode parar no primeiro lote: o registro 101 precisa aparecer.
test.describe.configure({ timeout: 90_000 });

test('a entrada do PDV mostra a loja e o operador depois dos 100 primeiros', async ({
  page,
  erp,
}) => {
  const store = await erp.store();
  // "zz" vai para o fim da ordem alfabética, depois de tudo o que os outros testes criam.
  await many(101, (n) =>
    erp.send('post', 'user', {
      name: `zz ${store.code} ${n}`,
      login: `z${store.code}${n}`,
      password: 'senha-de-teste',
      companies: [{ companyId: store.companyId, roleId: store.roleId }],
    }),
  );
  await many(101, (n) =>
    erp.send('post', 'company', { name: `zz ${store.code} ${n}`, type: 'Matriz' }),
  );

  await page.goto(`${PDV}/entrar`);
  await expect(
    page.getByLabel('Loja').locator('option', { hasText: `zz ${store.code} 101` }),
  ).toHaveCount(1);
  await page.getByLabel('Loja').selectOption({ label: store.companyName });
  await expect(
    page.getByLabel('Operador').locator('option', { hasText: `zz ${store.code} 101` }),
  ).toHaveCount(1);

  // A entrada do Gerencial usa as mesmas listas.
  await page.goto('/entrar');
  await expect(
    page.getByLabel('Loja').locator('option', { hasText: `zz ${store.code} 101` }),
  ).toHaveCount(1);
});

import assert from 'node:assert/strict';
import { mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { createRequire } from 'node:module';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import test from 'node:test';

const config = createRequire(import.meta.url)('../src/config.js');

test('o endereço digitado vira só a origem', () => {
  for (const [typed, origin] of [
    ['servidor:8081', 'http://servidor:8081'],
    ['  192.168.0.10:8081/  ', 'http://192.168.0.10:8081'],
    ['HTTPS://Loja.local/venda?x=1#y', 'https://loja.local'],
    ['http://servidor:80', 'http://servidor'],
  ])
    assert.equal(config.normalizeAddress(typed), origin, typed);
});

test('o que não é endereço é recusado', () => {
  for (const typed of [
    '',
    '   ',
    'ser vidor',
    'file:///C:/x',
    'javascript:alert(1)',
    'ftp://servidor',
    'http://usuario:senha@servidor',
    'http://',
    'C:\\loja',
    null,
    42,
  ])
    assert.equal(config.normalizeAddress(typed), null, String(typed));
});

test('a configuração guarda só os campos conhecidos e aguenta um arquivo estragado', () => {
  const folder = mkdtempSync(join(tmpdir(), 'erp-pdv-config-'));
  try {
    assert.deepEqual(config.read(folder), { ...config.DEFAULTS });
    config.write(folder, {
      endereco: 'servidor:8081/venda',
      telaCheia: 'sim',
      largura: 12,
      impressora: 7,
      outro: true,
    });
    assert.deepEqual(JSON.parse(readFileSync(join(folder, 'config.json'), 'utf8')), {
      ...config.DEFAULTS,
      endereco: 'http://servidor:8081',
    });
    writeFileSync(join(folder, 'config.json'), '{ pela metade');
    assert.deepEqual(config.read(folder), { ...config.DEFAULTS });
  } finally {
    rmSync(folder, { recursive: true, force: true });
  }
});

import { describe, expect, it } from 'vitest';
import { blockFor, blockMessage, blockSummary } from './blocks';

const product = {
  name: 'Leite 1L',
  blocks: [
    { type: 'Sale' as const, companyId: 2, reason: 'recolhimento do lote.' },
    { type: 'StockEntry' as const, companyId: null, reason: null },
  ],
};

describe('bloqueios do produto', () => {
  it('o bloqueio de uma loja não vale nas outras', () => {
    expect(blockFor(product, 'Sale', 2)).toBeDefined();
    expect(blockFor(product, 'Sale', 1)).toBeUndefined();
  });

  it('o bloqueio de todas vale em qualquer loja', () => {
    expect(blockFor(product, 'StockEntry', 99)).toBeDefined();
  });

  it('resume o alcance na lista', () => {
    expect(blockSummary(product, 'Sale')).toBe('Venda bloqueada em 1 loja');
    expect(blockSummary(product, 'StockEntry')).toBe('Entrada bloqueada');
    expect(blockSummary({ name: 'x', blocks: [] }, 'Sale')).toBeNull();
  });

  it('monta a mensagem com o motivo, sem repetir o ponto', () => {
    expect(blockMessage(product, blockFor(product, 'Sale', 2)!)).toBe(
      "A venda de 'Leite 1L' está bloqueada nesta loja. Motivo: recolhimento do lote.",
    );
  });
});

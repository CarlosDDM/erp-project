import { describe, expect, it } from 'vitest';
import { noteSuggestions } from './components/quick-pay';

describe('textos e contas das telas', () => {
  it('sugere as notas que cobrem a venda, sem repetir o valor exato', () => {
    expect(noteSuggestions(81.45)).toEqual([85, 90, 100, 200]);
    expect(noteSuggestions(100)).toEqual([200]);
    expect(noteSuggestions(7)).toEqual([10, 20, 50, 100]);
  });
});

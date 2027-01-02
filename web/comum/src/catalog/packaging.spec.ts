import { describe, expect, it } from 'vitest';
import { activePackagings, inUnits, lineName, packagesOf, scannedPackaging } from './packaging';

const box = { id: 3, name: 'Caixa com 12', units: 12 };

describe('embalagens', () => {
  it('ignora as desativadas e acha a lida pelo código', () => {
    const product = {
      packagings: [box, { ...box, id: 4, isActive: false }],
      scannedPackagingId: 3,
    };
    expect(activePackagings(product)).toEqual([box]);
    expect(scannedPackaging(product)).toBe(box);
    expect(scannedPackaging({ ...product, scannedPackagingId: 4 })).toBeNull();
  });

  it('converte caixas em unidades, e deixa a quantidade avulsa como veio', () => {
    expect(inUnits({ packagings: [box], scannedPackagingId: 3 }, null).quantity).toBe(12);
    expect(inUnits({ packagings: [box], scannedPackagingId: 3 }, 2).quantity).toBe(24);
    expect(inUnits({ packagings: [box] }, 2)).toEqual({ quantity: 2, note: null });
  });

  it('conta embalagens de uma linha e dá nome a ela', () => {
    expect(packagesOf({ quantity: 24, packageUnits: 12 })).toBe(2);
    expect(packagesOf({ quantity: 0.375, packageUnits: 1 })).toBe(0.375);
    expect(lineName({ productName: 'Suco', packagingName: 'Fardo' })).toBe('Suco, Fardo');
  });
});

import { settle } from './components/payment';

describe('pagamento', () => {
  it('soma em centavos, sem erro de arredondamento', () => {
    expect(
      settle(0.3, [
        { method: 'Cash', amount: 0.1 },
        { method: 'Pix', amount: 0.2 },
      ]),
    ).toEqual({ left: 0, change: 0 });
  });
  it('separa o que falta do troco', () => {
    expect(settle(51.5, [{ method: 'Pix', amount: 20 }])).toEqual({ left: 31.5, change: 0 });
    expect(settle(51.5, [{ method: 'Cash', amount: 70 }])).toEqual({ left: 0, change: 18.5 });
  });
});

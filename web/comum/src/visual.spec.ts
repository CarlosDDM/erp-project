import { HttpErrorResponse } from '@angular/common/http';
import { describe, expect, it } from 'vitest';
import { departmentColor, departmentIndex } from './catalog/departments';
import { ApiError } from './core/api';
import { differenceText } from './sales/closing-table';

describe('textos e contas das telas', () => {
  it('diz quanto faltou ou sobrou no caixa', () => {
    expect(differenceText(-1.5)).toBe('Faltaram R$ 1,50');
    expect(differenceText(2)).toBe('Sobraram R$ 2,00');
    expect(differenceText(0)).toBe('Conferido');
  });

  it('o erro inesperado mostra o código para o suporte', () => {
    const error = ApiError.from(
      new HttpErrorResponse({
        status: 500,
        error: { message: 'Ocorreu um erro inesperado.', traceId: 'abc-123' },
      }),
    );
    expect(error.text).toBe('Ocorreu um erro inesperado. Código para o suporte: abc-123');
  });

  it('a categoria herda a cor e o nome do departamento', () => {
    const node = (id: number, name: string, children: never[] = []) =>
      ({ id, name, level: 'Department', markupPercent: null, children }) as never;
    const index = departmentIndex([node(3, 'Frios', [node(9, 'Queijos') as never])]);
    expect(index.get(9)).toEqual({ id: 3, name: 'Frios', color: departmentColor(3) });
    expect(departmentColor(11)).toBe(departmentColor(3));
  });
});

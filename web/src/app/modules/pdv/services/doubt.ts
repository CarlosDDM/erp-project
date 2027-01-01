import { signal } from '@angular/core';
import { ApiError } from '../../../core/api/api';

/** Lê o que o servidor gravou. Lança `notSaved` quando a gravação conferida não está lá. */
export type Check = () => Promise<void>;

/** Sem resposta, ou com erro do servidor: a gravação pode ter entrado ou não. */
export const unsure = (error: unknown): boolean =>
  error instanceof ApiError && (error.status === 0 || error.status >= 500);

/** Vale conferir antes de falar: sem resposta, ou recusada porque algo já mudou. */
export const doubtful = (error: unknown): error is ApiError =>
  error instanceof ApiError && (unsure(error) || error.status === 409);

/** Resposta definitiva de uma conferência: o servidor respondeu e a gravação não está lá. */
export const notSaved = (message: string): ApiError => new ApiError(409, message);

/**
 * Uma gravação que ficou sem confirmação. Enquanto `unconfirmed` tiver valor, quem usa não deve gravar de
 * novo: repetir às cegas somaria o item ou o dinheiro duas vezes.
 */
export class Doubt {
  readonly unconfirmed = signal<Check | null>(null);

  async verify(check: Check): Promise<void> {
    try {
      await check();
      this.unconfirmed.set(null);
    } catch (error) {
      if (!unsure(error)) {
        this.unconfirmed.set(null);
        throw error;
      }
      this.unconfirmed.set(check);
      throw new ApiError(0, 'Não foi possível confirmar se a última operação foi gravada.');
    }
  }
}

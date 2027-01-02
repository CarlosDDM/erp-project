import { Injectable, computed, signal } from '@angular/core';

export interface Operator {
  companyId: number;
  companyName: string;
  userId: number;
  userName: string;
}

const KEY = 'erp.operador';

/**
 * Quem está operando e em qual loja. Enquanto a API não tem login, a pessoa escolhe na entrada, sem senha.
 * Quando o login existir, só esta classe e a tela de entrada mudam.
 */
@Injectable({ providedIn: 'root' })
export class Session {
  private readonly state = signal<Operator | null>(read());

  readonly operator = this.state.asReadonly();
  readonly companyId = computed(() => this.state()?.companyId);
  readonly userId = computed(() => this.state()?.userId);

  /** Para gravações: as telas que gravam só abrem com um operador escolhido. */
  get current(): Operator {
    const operator = this.state();
    if (!operator) throw new Error('Nenhum operador escolhido.');
    return operator;
  }

  enter(operator: Operator): void {
    this.state.set(operator);
    localStorage.setItem(KEY, JSON.stringify(operator));
  }

  leave(): void {
    this.state.set(null);
    localStorage.removeItem(KEY);
  }
}

function read(): Operator | null {
  try {
    const value = JSON.parse(localStorage.getItem(KEY) ?? 'null') as Operator | null;
    return value?.companyId && value.userId ? value : null;
  } catch {
    return null;
  }
}

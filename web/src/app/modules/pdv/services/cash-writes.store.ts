import { Injectable, inject, signal } from '@angular/core';
import { Observable, catchError, firstValueFrom, of, throwError } from 'rxjs';
import { ApiError, Schema } from '../../../core/api/api';
import { messageOf } from '../../../core/load';
import { Session } from '../../../core/session';
import { Toasts } from '../../../core/toasts';
import { CashRegisterService } from './cash-register.service';
import { Doubt, doubtful, notSaved } from './doubt';

type CashSession = Schema['CashSessionResponse'];
export type MovementKind = 'supply' | 'withdrawal';

/** Um suprimento ou sangria enviado e ainda não confirmado. */
interface Movement {
  kind: MovementKind;
  sessionId: number;
  amount: number;
  reason: string;
  /** Movimentações que o caixa já tinha antes do primeiro envio. */
  known: number[];
  /** Sem conferência: a tela recarregada precisa conferir antes de deixar registrar. */
  waiting: boolean;
}

/** Por operador: quem entra depois não vê nem apaga o que o outro ainda precisa conferir. */
const KEY = 'erp.caixa.movimento';

const WORDS = {
  supply: { type: 'Supply', the: 'O suprimento', that: 'Esse suprimento', end: 'registrado' },
  withdrawal: { type: 'Withdrawal', the: 'A sangria', that: 'Essa sangria', end: 'registrada' },
} as const;

const TIMED_OUT = 'o servidor não respondeu a tempo';

/**
 * Gravações do caixa: abrir, fechar, suprimento e sangria. Sem resposta, confere no servidor o que ficou
 * gravado em vez de repetir.
 */
@Injectable()
export class CashWrites {
  private readonly cashRegisterService = inject(CashRegisterService);
  private readonly session = inject(Session);
  private readonly toasts = inject(Toasts);
  private readonly doubt = new Doubt();
  private readonly running = signal(false);

  readonly busy = this.running.asReadonly();
  readonly unconfirmed = this.doubt.unconfirmed.asReadonly();

  constructor() {
    const movement = this.stored();
    if (movement?.waiting) this.doubt.unconfirmed.set(() => this.checkMovement(movement));
  }

  /** Devolve verdadeiro quando o caixa está aberto. */
  open(body: { companyId: number; userId: number; openingAmount: number }): Promise<boolean> {
    return this.run(async () => {
      try {
        await this.cashRegisterService.open(body);
      } catch (error) {
        if (!doubtful(error)) throw error;
        await this.doubt.verify(async () => {
          if (!(await this.current()))
            throw error.status === 409
              ? error
              : notSaved(`O caixa não foi aberto: ${TIMED_OUT}. Abra de novo.`);
        });
      }
      this.toasts.ok('Caixa aberto.');
    });
  }

  close(
    id: number,
    body: Parameters<CashRegisterService['close']>[1],
    closed: (session: CashSession) => void,
  ): Promise<boolean> {
    return this.run(async () => {
      try {
        closed(await this.cashRegisterService.close(id, body));
      } catch (error) {
        if (!doubtful(error)) throw error;
        await this.doubt.verify(async () => {
          const session = await firstValueFrom(
            this.cashRegisterService.closing(id, body.userId).pipe(absent),
          );
          if (!session)
            throw error.status === 409
              ? error
              : notSaved(`O caixa não foi fechado: ${TIMED_OUT}. Feche de novo.`);
          closed(session);
        });
      }
    });
  }

  /** Devolve verdadeiro quando o dinheiro está lançado no caixa. */
  move(kind: MovementKind, sessionId: number, amount: number, reason: string): Promise<boolean> {
    return this.run(async () => {
      const session = await this.current();
      if (session?.id !== sessionId) throw notSaved('Esse caixa não está mais aberto.');

      // Uma tentativa anterior igual pode ter entrado atrasada: nesse caso não vai de novo.
      const earlier = this.stored();
      const again =
        earlier?.kind === kind &&
        earlier.sessionId === sessionId &&
        earlier.amount === amount &&
        earlier.reason === reason
          ? earlier
          : null;
      if (again && entered(session, again)) {
        this.forget();
        this.toasts.ok(`${WORDS[kind].that} já tinha sido ${WORDS[kind].end}.`);
        return;
      }

      const movement: Movement = {
        kind,
        sessionId,
        amount,
        reason,
        known: again?.known ?? session.movements.map((m) => m.id),
        waiting: true,
      };
      this.remember(movement);
      const body = {
        userId: this.session.current.userId,
        amount,
        reason,
        expectedMovements: session.movements.length,
      };

      try {
        await (kind === 'supply'
          ? this.cashRegisterService.supply(sessionId, body)
          : this.cashRegisterService.withdraw(sessionId, body));
        this.registered(kind);
      } catch (error) {
        if (!doubtful(error)) {
          this.forget();
          throw error;
        }
        await this.doubt.verify(() => this.checkMovement(movement, error));
      }
    });
  }

  /** "Conferir de novo". */
  recheck(): Promise<boolean> {
    return this.run(() => this.doubt.verify(this.doubt.unconfirmed()!), true);
  }

  private async checkMovement(movement: Movement, failure?: ApiError): Promise<void> {
    const session = await this.current();
    if (session?.id !== movement.sessionId) {
      this.forget();
      throw notSaved(
        'O caixa desse lançamento não está mais aberto. Confira no Gerencial se ele entrou.',
      );
    }
    if (entered(session, movement)) return this.registered(movement.kind);

    // Fica anotado, sem travar: se a gravação chegar atrasada, a próxima tentativa percebe.
    this.remember({ ...movement, waiting: false });
    const words = WORDS[movement.kind];
    throw failure?.status === 409
      ? failure
      : notSaved(`${words.the} não foi ${words.end}: ${TIMED_OUT}. Registre de novo.`);
  }

  private key(): string {
    return `${KEY}.${this.session.current.userId}`;
  }

  private stored(): Movement | null {
    return JSON.parse(localStorage.getItem(this.key()) ?? 'null');
  }

  private remember(movement: Movement): void {
    localStorage.setItem(this.key(), JSON.stringify(movement));
  }

  private forget(): void {
    localStorage.removeItem(this.key());
  }

  private registered(kind: MovementKind): void {
    this.forget();
    this.toasts.ok(kind === 'supply' ? 'Suprimento registrado.' : 'Sangria registrada.');
  }

  /** O caixa aberto do operador; nulo quando não há. */
  private current(): Promise<CashSession | null> {
    return firstValueFrom(
      this.cashRegisterService.current({ userId: this.session.current.userId }).pipe(absent),
    );
  }

  /** Uma gravação por vez; enquanto houver uma sem confirmação, só a conferência passa. */
  private async run(action: () => Promise<void>, checking = false): Promise<boolean> {
    if (this.running() || (!checking && this.unconfirmed())) return false;
    this.running.set(true);

    try {
      await action();
      return true;
    } catch (error) {
      this.toasts.error(messageOf(error));
      return false;
    } finally {
      this.running.set(false);
    }
  }
}

/** 404 é resposta, não erro: não há o que se procurou. */
const absent = <T>(source: Observable<T>) =>
  source.pipe(catchError((e: ApiError) => (e.status === 404 ? of(null) : throwError(() => e))));

const entered = (session: CashSession, movement: Movement): boolean =>
  session.movements.some(
    (m) =>
      !movement.known.includes(m.id) &&
      m.type === WORDS[movement.kind].type &&
      m.amount === movement.amount &&
      m.reason === movement.reason,
  );

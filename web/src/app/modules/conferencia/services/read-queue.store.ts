import { Injectable, inject, signal } from '@angular/core';
import { Subject } from 'rxjs';
import { ApiError, BodyOf, Schema } from '../../../core/api/api';
import { messageOf } from '../../../core/load';
import { CountingService } from './counting.service';

export type Read = BodyOf<'post', '/api/Counting/{id}/reads'>;

export interface QueuedRead {
  noteId: number;
  /** Como a leitura é chamada nos avisos: o código ou o nome do produto. */
  label: string;
  body: Read;
}

export interface RejectedRead {
  noteId: number;
  id: string;
  label: string;
  reason: string;
}

const QUEUE = 'erp.conferencia.fila';
const REJECTED = 'erp.conferencia.recusadas';
const RETRY = [1_000, 2_000, 4_000, 8_000, 15_000];

/**
 * As leituras a enviar, guardadas no aparelho até o servidor responder. O leitor é mais rápido que a rede e a
 * conexão cai: nada se perde, e cada leitura leva um Id, então enviar de novo nunca soma duas vezes.
 */
@Injectable({ providedIn: 'root' })
export class ReadQueue {
  private readonly countingService = inject(CountingService);
  private sending = false;
  private failures = 0;
  private timer?: ReturnType<typeof setTimeout>;

  readonly pending = signal(read<QueuedRead>(QUEUE));
  readonly rejected = signal(read<RejectedRead>(REJECTED));
  /** A última tentativa ficou sem resposta. */
  readonly offline = signal(false);
  readonly answers = new Subject<{ noteId: number; answer: Schema['CountingReadResponse'] }>();
  /** Leituras recusadas, no momento em que acontecem, para o aviso sonoro. */
  readonly refusals = new Subject<RejectedRead>();

  constructor() {
    addEventListener('online', () => this.retryNow());
    document.addEventListener('visibilitychange', () => {
      if (document.visibilityState === 'visible') this.retryNow();
    });
    // Outra aba do mesmo aparelho mexe na mesma fila.
    addEventListener('storage', () => this.refresh());
    void this.send();
  }

  add(entry: QueuedRead): void {
    this.write(QUEUE, [...read<QueuedRead>(QUEUE), entry]);
    void this.send();
  }

  dismiss(noteId: number): void {
    this.write(
      REJECTED,
      read<RejectedRead>(REJECTED).filter((r) => r.noteId !== noteId),
    );
  }

  retryNow(): void {
    clearTimeout(this.timer);
    this.timer = undefined;
    void this.send();
  }

  /** Uma de cada vez, na ordem em que foram feitas. */
  private async send(): Promise<void> {
    if (this.sending || this.timer) return;
    this.sending = true;

    try {
      for (let next = read<QueuedRead>(QUEUE)[0]; next; next = read<QueuedRead>(QUEUE)[0]) {
        try {
          const answer = await this.countingService.read(next.noteId, next.body);
          this.remove(next);
          this.answers.next({ noteId: next.noteId, answer });
        } catch (error) {
          // Sem resposta ou erro do servidor: fica na fila e vai de novo.
          if (!(error instanceof ApiError) || error.status === 0 || error.status >= 500) {
            this.offline.set(true);
            const wait = RETRY[Math.min(this.failures++, RETRY.length - 1)];
            this.timer = setTimeout(() => {
              this.timer = undefined;
              void this.send();
            }, wait);
            return;
          }

          const refused = {
            noteId: next.noteId,
            id: next.body.id,
            label: next.label,
            reason: messageOf(error),
          };
          this.write(REJECTED, [...read<RejectedRead>(REJECTED), refused]);
          this.remove(next);
          this.refusals.next(refused);
        }

        this.failures = 0;
        this.offline.set(false);
      }
    } finally {
      this.sending = false;
    }
  }

  private remove(entry: QueuedRead): void {
    this.write(
      QUEUE,
      read<QueuedRead>(QUEUE).filter((q) => q.body.id !== entry.body.id),
    );
  }

  private write(key: string, value: unknown[]): void {
    localStorage.setItem(key, JSON.stringify(value));
    this.refresh();
  }

  private refresh(): void {
    this.pending.set(read<QueuedRead>(QUEUE));
    this.rejected.set(read<RejectedRead>(REJECTED));
  }
}

function read<T>(key: string): T[] {
  try {
    return JSON.parse(localStorage.getItem(key) ?? '[]') as T[];
  } catch {
    return [];
  }
}

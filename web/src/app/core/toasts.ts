import { Injectable, signal } from '@angular/core';

export interface Toast {
  id: number;
  text: string;
  kind: 'ok' | 'error';
}

@Injectable({ providedIn: 'root' })
export class Toasts {
  private next = 1;
  readonly items = signal<Toast[]>([]);

  ok(text: string): void {
    this.add(text, 'ok', 4000);
  }
  error(text: string): void {
    this.add(text, 'error', 9000);
  }
  close(id: number): void {
    this.items.update((list) => list.filter((t) => t.id !== id));
  }

  private add(text: string, kind: Toast['kind'], ms: number): void {
    const id = this.next++;
    // A mesma mensagem repetida substitui a anterior, para não empilhar.
    this.items.update((list) => [...list.filter((t) => t.text !== text), { id, text, kind }]);
    setTimeout(() => this.close(id), ms);
  }
}

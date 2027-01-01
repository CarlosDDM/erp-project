import { ChangeDetectionStrategy, Component, Injectable, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Button } from './button';
import { Dialog } from './dialog';
import { Field } from './field';

interface Question {
  title: string;
  text: string;
  action: string;
  danger?: boolean;
  reason?: string;
}

/** Pergunta antes de uma ação difícil de desfazer. Com `reason`, pede também um motivo. */
@Injectable({ providedIn: 'root' })
export class Confirm {
  private resolve?: (answer: string | null) => void;
  readonly question = signal<Question | null>(null);

  ask(question: Question): Promise<string | null> {
    this.resolve?.(null);
    this.question.set(question);
    return new Promise((resolve) => (this.resolve = resolve));
  }

  answer(value: string | null): void {
    this.question.set(null);
    this.resolve?.(value);
    this.resolve = undefined;
  }
}

@Component({
  selector: 'ui-confirm',
  imports: [Button, Dialog, Field, FormsModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `@if (confirm.question(); as q) {
    <ui-dialog [title]="q.title" [width]="460" (closed)="finish(null)">
      <form class="stack" (ngSubmit)="finish(q.reason ? reason().trim() : 'ok')">
        <p>{{ q.text }}</p>
        @if (q.reason) {
          <ui-field [label]="q.reason">
            <textarea name="reason" maxlength="500" [(ngModel)]="reason"></textarea>
          </ui-field>
        }
        <div class="row end">
          <button uiButton kind="secondary" type="button" (click)="finish(null)">Voltar</button>
          <button
            uiButton
            [kind]="q.danger ? 'danger' : 'primary'"
            [disabled]="q.reason && !reason().trim()"
          >
            {{ q.action }}
          </button>
        </div>
      </form>
    </ui-dialog>
  }`,
})
export class ConfirmDialog {
  protected readonly confirm = inject(Confirm);
  protected readonly reason = signal('');

  protected finish(value: string | null): void {
    this.reason.set('');
    this.confirm.answer(value);
  }
}

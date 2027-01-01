import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
  linkedSignal,
  output,
  signal,
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import type { Schema } from '../../core/api/api';
import { FORMATS } from '../../core/format';
import { Session } from '../../core/session';
import { createTask } from '../../core/task';
import { lineName } from '../catalog/packaging';
import { UI } from '../../ui';
import { ReturnsService } from './returns.service';

/** Item de uma venda e quanto dele ainda pode ser devolvido. */
export interface Returnable {
  item: Schema['OrderItemResponse'];
  left: number;
}
interface ReturnLine extends Returnable {
  quantity: number | null;
  restock: boolean;
}

@Component({
  selector: 'app-return-form',
  imports: [UI, FORMATS, FormsModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<form class="stack" (ngSubmit)="register()">
    <h3>O que está voltando?</h3>
    @for (l of lines(); track l.item.id) {
      <div class="line">
        <span
          >{{ name(l.item)
          }}<small class="soft">
            até {{ l.left | qty }}{{ l.item.packagingName ? ' unidades' : '' }}</small
          ></span
        ><ui-number
          [label]="'Quantidade de ' + name(l.item)"
          [value]="l.quantity"
          (valueChange)="edit(l, { quantity: $event })"
        />
        <label class="check"
          ><input
            type="checkbox"
            [name]="'r' + l.item.id"
            [checked]="l.restock"
            (change)="edit(l, { restock: !l.restock })"
          />
          Volta ao estoque</label
        >
      </div>
    }
    <ui-field label="Motivo"><input name="reason" maxlength="500" [(ngModel)]="reason" /></ui-field>
    <div class="row end">
      <button uiButton kind="secondary" type="button" (click)="canceled.emit()">Voltar</button
      ><button uiButton [busy]="task.busy()" [disabled]="!chosen().length">
        Registrar devolução
      </button>
    </div>
  </form>`,
  styles:
    'form { padding: 16px; background: var(--bg); border-radius: 8px; } .line { display: grid; grid-template-columns: 1fr 110px auto; align-items: center; gap: 12px; } @media (max-width: 560px) { .line { grid-template-columns: 1fr 110px; } .line .check { grid-column: 1 / -1; } }',
})
export class ReturnForm {
  readonly orderId = input.required<number>();
  readonly companyId = input.required<number>();
  readonly items = input.required<Returnable[]>();
  readonly registered = output<void>();
  readonly canceled = output<void>();
  private readonly returnsService = inject(ReturnsService);
  private readonly session = inject(Session);
  protected readonly task = createTask();
  protected readonly name = lineName;
  protected readonly reason = signal('');
  protected readonly lines = linkedSignal<ReturnLine[]>(() =>
    this.items().map((i) => ({ ...i, quantity: null, restock: true })),
  );
  protected readonly chosen = computed(() => this.lines().filter((l) => (l.quantity ?? 0) > 0));

  protected edit(line: ReturnLine, change: Partial<ReturnLine>): void {
    this.lines.update((list) =>
      list.map((l) => (l.item.id === line.item.id ? { ...l, ...change } : l)),
    );
  }

  protected async register(): Promise<void> {
    const items = this.chosen().map((l) => ({
      orderItemId: l.item.id,
      quantity: l.quantity!,
      returnToStock: l.restock,
    }));
    const body = {
      orderId: this.orderId(),
      companyId: this.companyId(),
      userId: this.session.current.userId,
      reason: this.reason().trim() || null,
      items,
    };
    if (
      await this.task.run(
        () => this.returnsService.create(body),
        'Devolução registrada. Aprove para reembolsar.',
      )
    )
      this.registered.emit();
  }
}

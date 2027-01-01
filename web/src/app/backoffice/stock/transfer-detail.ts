import { ChangeDetectionStrategy, Component, inject, input, output } from '@angular/core';
import { FORMATS } from '../../core/format';
import { load } from '../../core/load';
import { Session } from '../../core/session';
import { createTask } from '../../core/task';
import { UI } from '../../ui';
import { TransfersService } from './transfers.service';

@Component({
  selector: 'app-transfer-detail',
  imports: [UI, FORMATS],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<ui-load [of]="detail">
    @if (detail.data(); as d) {
      <div class="stack">
        <div class="row">
          <ui-badge [value]="d.status" /><span
            >{{ d.fromCompanyName }} para {{ d.toCompanyName }}</span
          >
        </div>
        <table>
          <thead>
            <tr>
              <th>Produto</th>
              <th class="num">Quantidade</th>
            </tr>
          </thead>
          <tbody>
            @for (i of d.items; track i.id) {
              <tr>
                <td>{{ i.productName }}</td>
                <td class="num">{{ i.quantity | qty }}</td>
              </tr>
            }
          </tbody>
        </table>
        <div class="row end">
          @if (d.status === 'Pending') {
            <button
              uiButton
              kind="secondary"
              type="button"
              [busy]="task.busy()"
              (click)="act('cancel')"
            >
              Cancelar transferência</button
            ><button uiButton type="button" [busy]="task.busy()" (click)="act('send')">
              Enviar
            </button>
          }
          @if (d.status === 'Sent') {
            <button uiButton type="button" [busy]="task.busy()" (click)="act('receive')">
              Confirmar recebimento
            </button>
          }
        </div>
      </div>
    }
  </ui-load>`,
})
export class TransferDetail {
  readonly id = input.required<number>();
  readonly changed = output<void>();
  private readonly transfersService = inject(TransfersService);
  private readonly session = inject(Session);
  protected readonly task = createTask();
  protected readonly detail = load(
    () => this.id(),
    (id) => this.transfersService.find(id),
  );

  protected async act(action: 'send' | 'receive' | 'cancel'): Promise<void> {
    const body = { userId: this.session.current.userId };
    const calls = {
      send: () => this.transfersService.send(this.id(), body),
      receive: () => this.transfersService.receive(this.id(), body),
      cancel: () => this.transfersService.cancel(this.id()),
    };
    const messages = {
      send: 'Transferência enviada.',
      receive: 'Transferência recebida.',
      cancel: 'Transferência cancelada.',
    };
    if (await this.task.run(calls[action], messages[action])) {
      this.detail.reload();
      this.changed.emit();
    }
  }
}

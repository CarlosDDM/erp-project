import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FORMATS } from '../../core/format';
import { load } from '../../core/load';
import { UI } from '../../ui';
import { TransferDetail } from './transfer-detail';
import { TransferForm } from './transfer-form';
import { TransfersService } from './transfers.service';

@Component({
  selector: 'app-transfers',
  imports: [UI, FORMATS, TransferForm, TransferDetail],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<ui-page-header
      title="Transferências"
      text="O estoque sai da origem no envio e entra no destino no recebimento."
      ><button uiButton type="button" (click)="creating.set(true)">
        Nova transferência
      </button></ui-page-header
    >
    <ui-panel
      ><ui-load [of]="transfers">
        @if (transfers.data(); as list) {
          @if (list.items.length) {
            <div class="scroll">
              <table>
                <thead>
                  <tr>
                    <th>Número</th>
                    <th>Data</th>
                    <th>De</th>
                    <th>Para</th>
                    <th>Situação</th>
                    <th><span class="soft">Ações</span></th>
                  </tr>
                </thead>
                <tbody>
                  @for (t of list.items; track t.id) {
                    <tr>
                      <td>{{ t.id }}</td>
                      <td>{{ t.createdAt | when }}</td>
                      <td>{{ t.fromCompanyName }}</td>
                      <td>{{ t.toCompanyName }}</td>
                      <td><ui-badge [value]="t.status" /></td>
                      <td class="num">
                        <button uiButton kind="quiet" type="button" (click)="opened.set(t.id)">
                          Ver transferência {{ t.id }}
                        </button>
                      </td>
                    </tr>
                  }
                </tbody>
              </table>
            </div>
            <ui-pagination [total]="list.totalCount" [size]="size" [(page)]="page" />
          } @else {
            <ui-empty text="Nenhuma transferência entre lojas." />
          }
        }</ui-load
    ></ui-panel>
    @if (opened(); as id) {
      <ui-dialog [title]="'Transferência ' + id" [width]="620" (closed)="opened.set(null)"
        ><app-transfer-detail [id]="id" (changed)="transfers.reload()"
      /></ui-dialog>
    }
    @if (creating()) {
      <ui-dialog title="Nova transferência" [width]="680" (closed)="creating.set(false)"
        ><app-transfer-form (created)="created($event)"
      /></ui-dialog>
    }`,
})
export class Transfers {
  private readonly transfersService = inject(TransfersService);
  protected readonly size = 20;
  protected readonly page = signal(1);
  protected readonly opened = signal<number | null>(null);
  protected readonly creating = signal(false);
  protected readonly transfers = load(
    () => ({ Page: this.page(), PageSize: this.size }),
    (query) => this.transfersService.list(query),
  );
  protected created(id: number): void {
    this.creating.set(false);
    this.transfers.reload();
    this.opened.set(id);
  }
}

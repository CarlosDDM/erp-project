import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FORMATS } from '@erp/comum/core/format';
import { load } from '@erp/comum/core/load';
import { openParam } from '@erp/comum/core/open-param';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { UI } from '@erp/comum/ui';
import { TransferDetail } from './transfer-detail';
import { TransferForm } from './transfer-form';
import { TransfersService } from './transfers.service';

@Component({
  selector: 'app-transfers',
  imports: [UI, FORMATS, RouterLink, TransferForm, TransferDetail],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<ui-page-header
      title="Transferências"
      text="O estoque sai da origem no envio e entra no destino no recebimento."
      ><button uiButton type="button" (click)="creating.set(true)">
        Nova transferência
      </button></ui-page-header
    >
    <ui-load [of]="transfers">
      @if (transfers.data(); as list) {
        @if (list.items.length) {
          <div class="box">
            <table class="list">
              <thead>
                <tr>
                  <th>Transferência</th>
                  <th>Data</th>
                  <th>De</th>
                  <th>Para</th>
                  <th>Situação</th>
                </tr>
              </thead>
              <tbody>
                @for (t of list.items; track t.id) {
                  <tr uiRow>
                    <th class="m-title">
                      <a
                        data-open
                        [routerLink]="[]"
                        [queryParams]="{ transferencia: t.id }"
                        queryParamsHandling="merge"
                        >Transferência {{ t.id }}</a
                      >
                    </th>
                    <td class="m-sub">{{ t.createdAt | when }}</td>
                    <td data-label="De">{{ t.fromCompanyName }}</td>
                    <td data-label="Para">{{ t.toCompanyName }}</td>
                    <td class="m-tag">
                      @if (t.status === 'Received') {
                        <span class="soft">{{ t.status | label }}</span>
                      } @else {
                        <ui-badge [value]="t.status" />
                      }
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
      }
    </ui-load>
    @if (opened.id(); as id) {
      <ui-dialog [title]="'Transferência ' + id" [width]="620" (closed)="opened.close()"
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
  protected readonly opened = openParam('transferencia');
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  protected readonly creating = signal(false);
  protected readonly transfers = load(
    () => ({ Page: this.page(), PageSize: this.size }),
    (query) => this.transfersService.list(query),
  );
  protected created(id: number): void {
    this.creating.set(false);
    this.transfers.reload();
    void this.router.navigate([], { relativeTo: this.route, queryParams: { transferencia: id } });
  }
}

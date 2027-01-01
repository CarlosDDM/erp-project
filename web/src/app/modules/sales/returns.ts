import { ChangeDetectionStrategy, Component, inject, linkedSignal, signal } from '@angular/core';
import { ReturnsService } from '../../shared/sales/returns.service';
import { lastDays, toInstants } from '../../core/dates';
import { FORMATS } from '../../core/format';
import { load } from '../../core/load';
import { CompanySelect } from '../../shared/stores/company-select';
import { ReturnDetail } from '../../shared/sales/return-detail';
import { UI } from '../../ui';
import { PeriodFilter } from '../../ui/period';

@Component({
  selector: 'app-returns',
  imports: [UI, FORMATS, PeriodFilter, CompanySelect, ReturnDetail],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<ui-page-header
      title="Devoluções"
      text="Para registrar uma nova, abra a venda e escolha Devolver itens."
    />
    <ui-panel
      ><ui-filters>
        <ui-period [(value)]="period" /><ui-field label="Loja"
          ><app-company-select empty="Todas as lojas" [(value)]="company"
        /></ui-field>
      </ui-filters>
      <ui-load [of]="returns">
        @if (returns.data(); as list) {
          @if (list.items.length) {
            <div class="scroll">
              <table>
                <thead>
                  <tr>
                    <th>Número</th>
                    <th>Data</th>
                    <th>Venda</th>
                    <th>Loja</th>
                    <th>Motivo</th>
                    <th class="num">Reembolsado</th>
                    <th><span class="soft">Ações</span></th>
                  </tr>
                </thead>
                <tbody>
                  @for (d of list.items; track d.id) {
                    <tr>
                      <td>{{ d.id }}</td>
                      <td>{{ d.createdAt | when }}</td>
                      <td>{{ d.orderId }}</td>
                      <td>{{ d.companyName }}</td>
                      <td>{{ d.reason ?? '–' }}</td>
                      <td class="num">{{ d.refundTotal | money }}</td>
                      <td class="num">
                        <button uiButton kind="quiet" type="button" (click)="opened.set(d.id)">
                          Ver devolução {{ d.id }}
                        </button>
                      </td>
                    </tr>
                  }
                </tbody>
              </table>
            </div>
            <ui-pagination [total]="list.totalCount" [size]="size" [(page)]="page" />
          } @else {
            <ui-empty text="Nenhuma devolução neste período." />
          }
        }</ui-load
    ></ui-panel>
    @if (opened(); as id) {
      <ui-dialog [title]="'Devolução ' + id" [width]="700" (closed)="opened.set(null)"
        ><app-return-detail [id]="id" (changed)="returns.reload()"
      /></ui-dialog>
    }`,
})
export class Returns {
  private readonly returnsService = inject(ReturnsService);
  protected readonly size = 20;
  protected readonly period = signal(lastDays(30));
  protected readonly company = signal<number | null>(null);
  protected readonly page = linkedSignal(() => {
    this.period();
    this.company();
    return 1;
  });
  protected readonly opened = signal<number | null>(null);
  protected readonly returns = load(
    () => ({
      CompanyId: this.company() ?? undefined,
      Page: this.page(),
      PageSize: this.size,
      ...toInstants(this.period()),
    }),
    (query) => this.returnsService.list(query),
  );
}

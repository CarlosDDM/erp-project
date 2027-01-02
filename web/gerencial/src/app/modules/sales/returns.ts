import { ChangeDetectionStrategy, Component, inject, linkedSignal, signal } from '@angular/core';
import { ReturnsService } from '@erp/comum/sales/returns.service';
import { lastDays, toInstants } from '@erp/comum/core/dates';
import { FORMATS } from '@erp/comum/core/format';
import { load } from '@erp/comum/core/load';
import { openParam } from '@erp/comum/core/open-param';
import { RouterLink } from '@angular/router';
import { CompanySelect } from '../../shared/stores/company-select';
import { ReturnDetail } from '@erp/comum/sales/return-detail';
import { UI } from '@erp/comum/ui';
import { PeriodFilter } from '@erp/comum/ui/period';

@Component({
  selector: 'app-returns',
  imports: [UI, FORMATS, RouterLink, PeriodFilter, CompanySelect, ReturnDetail],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<ui-page-header
      title="Devoluções"
      text="Para registrar uma nova, abra a venda e escolha Devolver itens."
    />
    <ui-filters>
      <ui-period [(value)]="period" /><ui-field label="Loja"
        ><app-company-select empty="Todas as lojas" [(value)]="company"
      /></ui-field>
    </ui-filters>
    <ui-load [of]="returns">
      @if (returns.data(); as list) {
        @if (list.items.length) {
          <div class="box">
            <table class="list">
              <thead>
                <tr>
                  <th>Devolução</th>
                  <th>Data</th>
                  <th>Venda</th>
                  <th>Loja</th>
                  <th>Motivo</th>
                  <th class="num">Reembolsado</th>
                </tr>
              </thead>
              <tbody>
                @for (d of list.items; track d.id) {
                  <tr uiRow>
                    <th class="m-title">
                      <a
                        data-open
                        [routerLink]="[]"
                        [queryParams]="{ devolucao: d.id }"
                        queryParamsHandling="merge"
                        >Devolução {{ d.id }}</a
                      >
                    </th>
                    <td class="m-sub">{{ d.createdAt | when }}</td>
                    <td data-label="Venda">{{ d.orderId }}</td>
                    <td class="m-hide">{{ d.companyName }}</td>
                    <td data-label="Motivo">{{ d.reason ?? '–' }}</td>
                    <td class="num strong m-value">{{ d.refundTotal | money }}</td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
          <ui-pagination [total]="list.totalCount" [size]="size" [(page)]="page" />
        } @else {
          <ui-empty text="Nenhuma devolução neste período." />
        }
      }
    </ui-load>
    @if (opened.id(); as id) {
      <ui-dialog [title]="'Devolução ' + id" [width]="700" (closed)="opened.close()"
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
  protected readonly opened = openParam('devolucao');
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

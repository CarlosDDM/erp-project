import {
  ChangeDetectionStrategy,
  Component,
  inject,
  input,
  linkedSignal,
  signal,
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Api, Schema } from '../core/api/api';
import { lastDays, toInstants } from '../core/dates';
import { FORMATS } from '../core/format';
import { load } from '../core/load';
import { UI } from '../ui';
import { PeriodFilter } from '../ui/period';
import { CompanySelect } from './company-select';
import { OrderDetail } from './order-detail';

/** Vendas com filtros; ao abrir uma, mostra o detalhe e as ações. Usada no PDV e na administração. */
@Component({
  selector: 'app-order-list',
  imports: [UI, FORMATS, FormsModule, PeriodFilter, CompanySelect, OrderDetail],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: ` <div class="row filters">
      <ui-period [value]="period()" (valueChange)="period.set($event); page.set(1)" />
      <ui-field label="Situação"
        ><select [ngModel]="status()" (ngModelChange)="status.set($event); page.set(1)">
          <option [ngValue]="undefined">Todas</option>
          @for (s of statuses; track s) {
            <option [ngValue]="s">{{ s | label }}</option>
          }
        </select></ui-field
      >
      @if (!fixedCompany()) {
        <ui-field label="Loja"
          ><app-company-select
            empty="Todas as lojas"
            [value]="company()"
            (valueChange)="company.set($event); page.set(1)"
        /></ui-field>
      }
    </div>
    <ui-load [of]="orders">
      @if (orders.data(); as list) {
        @if (list.items.length) {
          <div class="scroll">
            <table>
              <thead>
                <tr>
                  <th>Venda</th>
                  <th>Data</th>
                  <th>Loja</th>
                  <th>Operador</th>
                  <th>Situação</th>
                  <th class="num">Total</th>
                  <th><span class="soft">Ações</span></th>
                </tr>
              </thead>
              <tbody>
                @for (o of list.items; track o.id) {
                  <tr>
                    <td>{{ o.id }}</td>
                    <td>{{ o.paidAt ?? o.createdAt | when }}</td>
                    <td>{{ o.companyName }}</td>
                    <td>{{ o.userName }}</td>
                    <td><ui-badge [value]="o.status" /></td>
                    <td class="num">{{ o.amount | money }}</td>
                    <td class="num">
                      <button uiButton kind="quiet" type="button" (click)="opened.set(o.id)">
                        Ver venda {{ o.id }}
                      </button>
                    </td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
          <ui-pagination [total]="list.totalCount" [size]="size" [(page)]="page" />
        } @else {
          <ui-empty text="Nenhuma venda neste período." />
        }
      }
    </ui-load>
    @if (opened(); as id) {
      <ui-dialog [title]="'Venda ' + id" [width]="760" (closed)="opened.set(null)"
        ><app-order-detail [id]="id" (changed)="orders.reload()"
      /></ui-dialog>
    }`,
  styles: '.filters { align-items: flex-end; margin-bottom: 20px; }',
})
export class OrderList {
  readonly fixedCompany = input<number>();
  private readonly api = inject(Api);
  protected readonly size = 20;
  protected readonly statuses: Schema['OrderStatus'][] = ['Approved', 'Pending', 'Canceled'];
  protected readonly period = signal(lastDays(7));
  protected readonly status = signal<Schema['OrderStatus'] | undefined>(undefined);
  protected readonly company = linkedSignal<number | null>(() => this.fixedCompany() ?? null);
  protected readonly page = signal(1);
  protected readonly opened = signal<number | null>(null);
  protected readonly orders = load(
    () => ({
      Page: this.page(),
      PageSize: this.size,
      CompanyId: this.company() ?? undefined,
      Status: this.status(),
      ...toInstants(this.period()),
    }),
    (query) => this.api.get('/api/Order', { query }),
  );
}

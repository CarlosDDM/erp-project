import { ChangeDetectionStrategy, Component, inject, linkedSignal, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { PurchasesService } from './purchases.service';
import { lastDays, toInstants } from '../../core/dates';
import { FORMATS } from '../../core/format';
import { load } from '../../core/load';
import { Lookups } from '../../shared/stores/lookups';
import { UI } from '../../ui';
import { PeriodFilter } from '../../ui/period';

@Component({
  selector: 'app-purchases',
  imports: [UI, FORMATS, FormsModule, RouterLink, PeriodFilter],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<ui-page-header title="Compras"
      ><a uiButton routerLink="/backoffice/compras/nova">Registrar compra</a></ui-page-header
    >
    <ui-panel
      ><ui-filters>
        <ui-period [(value)]="period" /><ui-field label="Fornecedor"
          ><select [(ngModel)]="supplier">
            <option [ngValue]="undefined">Todos</option>
            @for (s of suppliers.data(); track s.id) {
              <option [ngValue]="s.id">{{ s.name }}</option>
            }
          </select></ui-field
        >
      </ui-filters>
      <ui-load [of]="purchases">
        @if (purchases.data(); as list) {
          @if (list.items.length) {
            <div class="scroll">
              <table>
                <thead>
                  <tr>
                    <th>Data</th>
                    <th>Fornecedor</th>
                    <th>Loja</th>
                    <th>Produto</th>
                    <th class="num">Qtd.</th>
                    <th class="num">Preço</th>
                    <th class="num">Custo real</th>
                    <th class="num">Custo líquido</th>
                  </tr>
                </thead>
                <tbody>
                  @for (p of list.items; track p.id) {
                    <tr>
                      <td>{{ p.createdAt | when }}</td>
                      <td>{{ p.supplierName }}</td>
                      <td>{{ p.companyName }}</td>
                      <td class="strong">{{ p.productName }}</td>
                      <td class="num">{{ p.quantity | qty }}</td>
                      <td class="num">{{ p.unitPrice | money }}</td>
                      <td class="num">{{ p.realTotal | money }}</td>
                      <td class="num">{{ p.netTotal | money }}</td>
                    </tr>
                  }
                </tbody>
              </table>
            </div>
            <ui-pagination [total]="list.totalCount" [size]="size" [(page)]="page" />
          } @else {
            <ui-empty text="Nenhuma compra neste período." />
          }
        }</ui-load
    ></ui-panel>`,
})
export class Purchases {
  private readonly purchasesService = inject(PurchasesService);
  protected readonly suppliers = inject(Lookups).suppliers();
  protected readonly size = 20;
  protected readonly period = signal(lastDays(30));
  protected readonly supplier = signal<number | undefined>(undefined);
  protected readonly page = linkedSignal(() => {
    this.period();
    this.supplier();
    return 1;
  });
  protected readonly purchases = load(
    () => ({
      Page: this.page(),
      PageSize: this.size,
      SupplierId: this.supplier(),
      ...toInstants(this.period()),
    }),
    (query) => this.purchasesService.list(query),
  );
}

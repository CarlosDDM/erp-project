import {
  ChangeDetectionStrategy,
  Component,
  inject,
  input,
  linkedSignal,
  signal,
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import { FORMATS } from '@erp/comum/core/format';
import { load } from '@erp/comum/core/load';
import { UI } from '@erp/comum/ui';
import { StockService } from './stock.service';

@Component({
  selector: 'app-stock-balances',
  imports: [UI, FORMATS, FormsModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<ui-filters
      ><ui-search
        label="Buscar produto"
        placeholder="Nome ou código de barras"
        [(value)]="search"
      /><label class="check"
        ><input type="checkbox" [ngModel]="available()" (ngModelChange)="available.set($event)" />
        Só com saldo</label
      ></ui-filters
    >
    <ui-load [of]="balances">
      @if (balances.data(); as list) {
        @if (list.items.length) {
          <div class="box">
            <table class="list">
              <thead>
                <tr>
                  <th>Produto</th>
                  <th>Código de barras</th>
                  <th>Loja</th>
                  <th class="num">Saldo</th>
                  <th>Última mudança</th>
                </tr>
              </thead>
              <tbody>
                @for (s of list.items; track s.id) {
                  <tr>
                    <th class="m-title">{{ s.productName }}</th>
                    <td class="soft m-hide">{{ s.barcode ?? '–' }}</td>
                    <td class="m-sub">{{ s.companyName }}</td>
                    <td class="num strong m-value" [class.bad]="s.quantity === 0">
                      {{ s.quantity | qty }}
                    </td>
                    <td data-label="Última mudança">{{ s.updatedAt ?? s.createdAt | when }}</td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
          <ui-pagination [total]="list.totalCount" [size]="size" [(page)]="page" />
        } @else {
          <ui-empty text="Nenhum saldo encontrado. Registre uma compra ou faça um ajuste." />
        }
      }
    </ui-load>`,
})
export class StockBalances {
  readonly companyId = input<number | null>(null);
  private readonly stockService = inject(StockService);
  protected readonly size = 20;
  protected readonly search = signal('');
  protected readonly available = signal(false);
  protected readonly page = linkedSignal(() => {
    this.companyId();
    this.search();
    this.available();
    return 1;
  });
  protected readonly balances = load(
    () => ({
      CompanyId: this.companyId() ?? undefined,
      Search: this.search(),
      OnlyAvailable: this.available(),
      Page: this.page(),
      PageSize: this.size,
    }),
    (query) => this.stockService.balances(query),
  );
  reload(): void {
    this.balances.reload();
  }
}

import {
  ChangeDetectionStrategy,
  Component,
  inject,
  input,
  linkedSignal,
  signal,
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import { FORMATS } from '../../core/format';
import { load } from '../../core/load';
import { UI } from '../../ui';
import { ProductThumb } from '../../ui/product-thumb';
import { StockService } from './stock.service';

@Component({
  selector: 'app-stock-balances',
  imports: [UI, FORMATS, FormsModule, ProductThumb],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<ui-panel
    ><ui-filters
      ><ui-field label="Buscar"
        ><input
          maxlength="100"
          placeholder="Nome ou código"
          [ngModel]="search()"
          (change)="search.set($any($event.target).value.trim())" /></ui-field
      ><label class="check"
        ><input type="checkbox" [(ngModel)]="available" /> Só com saldo</label
      ></ui-filters
    >
    <ui-load [of]="balances">
      @if (balances.data(); as list) {
        @if (list.items.length) {
          <div class="scroll">
            <table>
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
                    <td class="strong">
                      <span class="item"
                        ><ui-product-thumb [name]="s.productName" />{{ s.productName }}</span
                      >
                    </td>
                    <td>{{ s.barcode ?? '–' }}</td>
                    <td>{{ s.companyName }}</td>
                    <td class="num strong" [class.bad]="s.quantity === 0">
                      {{ s.quantity | qty }}
                    </td>
                    <td>{{ s.updatedAt ?? s.createdAt | when }}</td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
          <ui-pagination [total]="list.totalCount" [size]="size" [(page)]="page" />
        } @else {
          <ui-empty text="Nenhum saldo encontrado. Registre uma compra ou faça um ajuste." />
        }
      }</ui-load
  ></ui-panel>`,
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

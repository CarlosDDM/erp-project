import { ChangeDetectionStrategy, Component, inject, linkedSignal, signal } from '@angular/core';
import { PurchasesService } from './purchases.service';
import { FORMATS } from '@erp/comum/core/format';
import { load } from '@erp/comum/core/load';
import { SupplierSearch } from '../suppliers/supplier-search';
import { UI } from '@erp/comum/ui';

@Component({
  selector: 'app-old-purchases',
  imports: [UI, FORMATS, SupplierSearch],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<p class="soft">Compras registradas antes da entrada com nota.</p>
    <ui-filters>
      <ui-field label="Fornecedor"
        ><app-supplier-search placeholder="Todos os fornecedores" [(value)]="supplier"
      /></ui-field>
    </ui-filters>
    <ui-load [of]="purchases">
      @if (purchases.data(); as list) {
        @if (list.items.length) {
          <div class="box">
            <table class="list">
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
                    <td class="m-sub">{{ p.createdAt | when }}</td>
                    <td data-label="Fornecedor">{{ p.supplierName }}</td>
                    <td data-label="Loja">{{ p.companyName }}</td>
                    <th class="m-title">{{ p.productName }}</th>
                    <td class="num" data-label="Quantidade">{{ p.quantity | qty }}</td>
                    <td class="num" data-label="Preço">{{ p.unitPrice | money }}</td>
                    <td class="num m-value">{{ p.realTotal | money }}</td>
                    <td class="num" data-label="Custo líquido">{{ p.netTotal | money }}</td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
          <ui-pagination [total]="list.totalCount" [size]="size" [(page)]="page" />
        } @else {
          <ui-empty text="Nenhuma compra sem nota." />
        }
      }
    </ui-load>`,
})
export class OldPurchases {
  private readonly purchasesService = inject(PurchasesService);
  protected readonly size = 20;
  protected readonly supplier = signal<number | null>(null);
  protected readonly page = linkedSignal(() => {
    this.supplier();
    return 1;
  });
  protected readonly purchases = load(
    () => ({
      Page: this.page(),
      PageSize: this.size,
      SupplierId: this.supplier() ?? undefined,
    }),
    (query) => this.purchasesService.list(query),
  );
}

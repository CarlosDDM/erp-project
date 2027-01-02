import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { FORMATS } from '@erp/comum/core/format';

/**
 * Para onde vai o dinheiro de uma venda: azul é custo, verde é lucro e vermelho é prejuízo.
 * O risco marca o preço recomendado. Os valores também estão escritos, sem depender da cor.
 */
@Component({
  selector: 'app-price-bar',
  imports: [FORMATS],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `@if (cost() !== null) {
      <div class="bar" aria-hidden="true">
        <i class="cost" [style.width.%]="parts().cost"></i>
        @if (parts().profit) {
          <i class="profit" [style.width.%]="parts().profit"></i>
        }
        @if (parts().loss) {
          <i class="loss" [style.width.%]="parts().loss"></i>
        }
        @if (parts().mark !== null) {
          <i class="mark" [style.left.%]="parts().mark"></i>
        }
      </div>
      <div class="text">
        <span
          >Custo {{ cost() | money }}
          @if (realCost() !== cost()) {
            <span class="soft"> (pago {{ realCost() | money }})</span>
          }
        </span>
        @if (price() !== null) {
          <b [class.bad]="price()! < cost()!"
            >{{ price()! < cost()! ? 'Prejuízo' : 'Lucro' }} {{ gain() | money }}</b
          >
        }
      </div>
    } @else {
      <span class="soft">Sem custo: registre uma compra ou ajuste o estoque com custo.</span>
    }`,
  styles: `
    :host {
      display: block;
      min-width: 220px;
    }
    .bar {
      position: relative;
      display: flex;
      height: 10px;
      border-radius: 3px;
      background: var(--neutral);
    }
    i {
      display: block;
      height: 100%;
    }
    .cost {
      background: var(--action);
    }
    .profit {
      background: var(--green);
    }
    .loss {
      background: repeating-linear-gradient(135deg, var(--red) 0 6px, #e0566c 6px 10px);
    }
    .mark {
      position: absolute;
      top: -4px;
      height: 18px;
      width: 3px;
      margin-left: -3px;
      background: var(--ink);
    }
    .text {
      display: flex;
      flex-wrap: wrap;
      justify-content: space-between;
      column-gap: 12px;
      margin-top: 6px;
      font-size: 14px;
    }
    .text b {
      font-weight: 600;
    }
  `,
})
export class PriceBar {
  readonly cost = input.required<number | null>();
  readonly realCost = input.required<number | null>();
  readonly price = input.required<number | null>();
  readonly recommended = input.required<number | null>();
  protected readonly gain = computed(() => Math.abs((this.price() ?? 0) - (this.cost() ?? 0)));
  protected readonly parts = computed(() => {
    const cost = this.cost() ?? 0,
      price = this.price() ?? cost,
      recommended = this.recommended();
    const share = (value: number) => (value / Math.max(cost, price, recommended ?? 0, 0.01)) * 100;
    const loss = Math.max(0, cost - price);
    // No prejuízo, a parte do custo que o preço não cobre fica em vermelho.
    return {
      cost: share(cost - loss),
      profit: share(Math.max(0, price - cost)),
      loss: share(loss),
      mark: recommended === null ? null : share(recommended),
    };
  });
}

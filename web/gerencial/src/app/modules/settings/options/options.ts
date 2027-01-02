import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import type { Schema } from '../../../core/api/api';
import { load } from '@erp/comum/core/load';
import { createTask } from '@erp/comum/core/task';
import { CompanySelect } from '../../../shared/stores/company-select';
import { UI } from '@erp/comum/ui';
import { OptionsService } from './options.service';

type Key = 'askOpeningCash' | 'countCashOnClose' | 'checkGoods';

const OPTIONS: { key: Key; title: string; on: string; off: string }[] = [
  {
    key: 'askOpeningCash',
    title: 'Pedir o dinheiro da gaveta ao abrir',
    on: 'Antes de vender, o operador informa quanto há na gaveta.',
    off: 'O caixa abre sozinho na primeira venda. O sistema não sabe quanto há na gaveta.',
  },
  {
    key: 'countCashOnClose',
    title: 'Contar o dinheiro ao fechar',
    on: 'O operador conta o dinheiro e os comprovantes, e a diferença aparece.',
    off: 'O fechamento só mostra o total por forma de pagamento. Sangria e reembolso não são recusados por falta de dinheiro.',
  },
  {
    key: 'checkGoods',
    title: 'Conferir a mercadoria antes de entrar no estoque',
    on: 'Toda nota é contada na Conferência antes de somar no estoque.',
    off: 'A nota lançada pode ser concluída direto, sem contagem.',
  },
];

const word = (value: boolean) => (value ? 'ligado' : 'desligado');

@Component({
  selector: 'app-options',
  imports: [UI, CompanySelect],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<ui-page-header
      title="Opções"
      text="Como o caixa e a entrada de mercadoria funcionam. No caixa, a mudança vale para os abertos daqui em diante."
    />
    <ui-field label="Vale para" class="scope"
      ><app-company-select
        empty="Todas as lojas"
        [value]="store()"
        (valueChange)="store.set($event)"
    /></ui-field>
    <ui-load [of]="options">
      @if (current(); as o) {
        <ui-panel box>
          @for (option of list; track option.key) {
            <section>
              <div>
                <h2 [id]="option.key">{{ option.title }}</h2>
                <p>{{ o.effective[option.key] ? option.on : option.off }}</p>
                <small class="soft">{{ source(o, option.key) }}</small>
              </div>
              <select
                [attr.aria-labelledby]="option.key"
                [disabled]="task.busy()"
                (change)="save(o, option.key, $event)"
              >
                <option value="" [selected]="choice(o, option.key) === null">
                  {{ inherited(o, option.key) }}
                </option>
                <option value="true" [selected]="choice(o, option.key) === true">
                  {{ store() === null ? 'Ligado' : 'Ligado nesta loja' }}
                </option>
                <option value="false" [selected]="choice(o, option.key) === false">
                  {{ store() === null ? 'Desligado' : 'Desligado nesta loja' }}
                </option>
              </select>
            </section>
          }
        </ui-panel>
        @if (o.effective.countCashOnClose && !o.effective.askOpeningCash) {
          <p class="soft note">
            Como o caixa abre sem informar o dinheiro, ao fechar o dinheiro contado fica registrado
            sem comparação. Pix e cartão são conferidos.
          </p>
        }
      }
    </ui-load>`,
  styles: `
    .scope {
      max-width: 360px;
      margin-bottom: 16px;
    }
    ui-panel {
      max-width: 880px;
    }
    section {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      justify-content: space-between;
      gap: 12px 24px;
      padding: 16px 0;
      border-top: 1px solid var(--line);
    }
    section:first-of-type {
      padding-top: 0;
      border-top: 0;
    }
    section:last-of-type {
      padding-bottom: 0;
    }
    section > div {
      flex: 1 1 320px;
    }
    h2 {
      font-size: 17px;
    }
    p {
      margin: 4px 0;
    }
    select {
      width: min(100%, 300px);
    }
    .note {
      margin-top: 12px;
    }
  `,
})
export class Options {
  private readonly optionsService = inject(OptionsService);
  protected readonly task = createTask();
  protected readonly list = OPTIONS;
  protected readonly store = signal<number | null>(null);
  protected readonly options = load(
    () => ({ store: this.store() }),
    ({ store }) => this.optionsService.find(store),
  );
  /** Só o que é da loja escolhida: enquanto a outra carrega, os valores antigos não valem. */
  protected readonly current = computed(() => {
    const data = this.options.data();
    return data && (data.store != null) === (this.store() !== null) && !this.options.loading()
      ? data
      : undefined;
  });

  /** O que esta tela escolheu; nulo herda. */
  protected choice(o: Schema['OptionsResponse'], key: Key): boolean | null {
    return (this.store() === null ? o.general : o.store!)[key] ?? null;
  }

  protected inherited(o: Schema['OptionsResponse'], key: Key): string {
    return this.store() === null
      ? `Padrão do sistema (${word(o.defaults[key])})`
      : `Igual às outras lojas (${word(o.general[key] ?? o.defaults[key])})`;
  }

  /** De onde vem o valor que está valendo. */
  protected source(o: Schema['OptionsResponse'], key: Key): string {
    const value = word(o.effective[key]);
    if (this.store() !== null && o.store![key] != null)
      return `Está ${value}: vale a exceção desta loja.`;
    if (o.general[key] != null) return `Está ${value}: escolhido para todas as lojas.`;
    return `Está ${value}: é o padrão do sistema.`;
  }

  protected async save(o: Schema['OptionsResponse'], key: Key, event: Event): Promise<void> {
    const value = (event.target as HTMLSelectElement).value;
    const chosen = this.store() === null ? o.general : o.store!;
    const body = {
      askOpeningCash: chosen.askOpeningCash,
      countCashOnClose: chosen.countCashOnClose,
      checkGoods: chosen.checkGoods,
      [key]: value === '' ? null : value === 'true',
    };
    await this.task.run(() => this.optionsService.save(this.store(), body), 'Opção salva.');
    // Relê mesmo quando falha, para a tela mostrar o que está gravado.
    this.options.reload();
  }
}

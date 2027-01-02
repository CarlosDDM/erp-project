import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
  linkedSignal,
  output,
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import type { Schema } from '../../../core/api/api';
import { Session } from '@erp/comum/core/session';
import { createTask } from '@erp/comum/core/task';
import type { BlockType } from '@erp/comum/catalog/blocks';
import { Lookups } from '../../../shared/stores/lookups';
import { UI } from '@erp/comum/ui';
import { ProductsService } from './products.service';

type Scope = 'none' | 'all' | 'some';

interface Choice {
  scope: Scope;
  companyIds: number[];
  reason: string;
}

const kinds: { type: BlockType; title: string; effect: string }[] = [
  {
    type: 'Sale',
    title: 'Venda',
    effect:
      'Bloqueada, a loja não vende o produto nem finaliza venda aberta com ele. Devolver e cancelar continuam permitidos.',
  },
  {
    type: 'StockEntry',
    title: 'Entrada no estoque',
    effect:
      'Bloqueada, a loja não compra, não recebe nova transferência nem ajusta para mais. Saídas e o que já está a caminho continuam permitidos.',
  },
];

function choiceOf(product: Schema['ProductResponse'], type: BlockType): Choice {
  const blocks = product.blocks.filter((b) => b.type === type);
  const companyIds = blocks.map((b) => b.companyId).filter((id): id is number => id !== null);

  return {
    scope: !blocks.length ? 'none' : companyIds.length < blocks.length ? 'all' : 'some',
    companyIds,
    reason: blocks[0]?.reason ?? '',
  };
}

/** O que vai para a API: o estado completo de um tipo de bloqueio. */
function stateOf({ scope, companyIds, reason }: Choice) {
  return {
    allCompanies: scope === 'all',
    companyIds: scope === 'some' ? [...companyIds].sort((a, b) => a - b) : [],
    reason: scope === 'none' ? null : reason.trim() || null,
  };
}

@Component({
  selector: 'app-product-blocks',
  imports: [UI, FormsModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<form class="stack" (ngSubmit)="save()">
    @for (k of kinds; track k.type) {
      @let c = choices()[k.type];
      <fieldset>
        <legend>{{ k.title }}</legend>
        <p class="soft">{{ k.effect }}</p>
        @for (s of scopes; track s.value) {
          <label class="check"
            ><input
              type="radio"
              [name]="k.type"
              [value]="s.value"
              [ngModel]="c.scope"
              (ngModelChange)="change(k.type, { scope: $event })"
            />
            {{ s.label }}</label
          >
        }
        @if (c.scope === 'some') {
          <div class="stores" role="group" [attr.aria-label]="'Lojas: ' + k.title">
            @for (s of companies.data(); track s.id) {
              <label class="check"
                ><input
                  type="checkbox"
                  [checked]="c.companyIds.includes(s.id)"
                  (change)="toggle(k.type, s.id)"
                />
                {{ s.name }}</label
              >
            }
          </div>
          @if (!c.companyIds.length) {
            <p class="bad">Marque pelo menos uma loja.</p>
          }
        }
        @if (c.scope !== 'none') {
          <ui-field
            [label]="'Motivo do bloqueio: ' + k.title"
            hint="Opcional. Aparece para quem for recusado."
            ><input
              maxlength="200"
              [name]="k.type + '-reason'"
              [ngModel]="c.reason"
              (ngModelChange)="change(k.type, { reason: $event })"
          /></ui-field>
        }
      </fieldset>
    }
    <div class="row end">
      <button uiButton [busy]="task.busy()" [disabled]="!valid()">Salvar bloqueios</button>
    </div>
  </form>`,
  styles: `
    fieldset {
      display: grid;
      gap: 8px;
      margin: 0;
      padding: 8px 16px 14px;
      border: 1px solid var(--line);
      border-radius: 8px;
    }
    legend {
      padding: 0 8px;
      font-weight: 600;
    }
    .stores {
      display: grid;
      max-height: 200px;
      overflow: auto;
      padding-left: 30px;
    }
  `,
})
export class ProductBlocks {
  readonly product = input.required<Schema['ProductResponse']>();
  readonly saved = output<void>();
  private readonly productsService = inject(ProductsService);
  private readonly session = inject(Session);
  protected readonly companies = inject(Lookups).companies();
  protected readonly task = createTask();
  protected readonly kinds = kinds;
  protected readonly scopes: { value: Scope; label: string }[] = [
    { value: 'none', label: 'Liberado' },
    { value: 'all', label: 'Bloqueado em todas as lojas' },
    { value: 'some', label: 'Bloqueado em algumas lojas' },
  ];
  protected readonly choices = linkedSignal<Record<BlockType, Choice>>(() => ({
    Sale: choiceOf(this.product(), 'Sale'),
    StockEntry: choiceOf(this.product(), 'StockEntry'),
  }));
  protected readonly valid = computed(() =>
    Object.values(this.choices()).every((c) => c.scope !== 'some' || c.companyIds.length > 0),
  );

  protected change(type: BlockType, change: Partial<Choice>): void {
    this.choices.update((all) => ({ ...all, [type]: { ...all[type], ...change } }));
  }

  protected toggle(type: BlockType, id: number): void {
    const { companyIds } = this.choices()[type];
    this.change(type, {
      companyIds: companyIds.includes(id)
        ? companyIds.filter((other) => other !== id)
        : [...companyIds, id],
    });
  }

  protected async save(): Promise<void> {
    const { id } = this.product();
    const { userId } = this.session.current;
    // Só o que mudou, para não regravar o motivo de um bloqueio que ninguém mexeu.
    const changed = kinds
      .map(({ type }) => ({
        type,
        state: stateOf(this.choices()[type]),
        before: stateOf(choiceOf(this.product(), type)),
      }))
      .filter((k) => JSON.stringify(k.state) !== JSON.stringify(k.before));

    const done = await this.task.run(
      async () => {
        for (const { type, state } of changed)
          await this.productsService.setBlock(id, type, { ...state, userId });
      },
      changed.length ? 'Bloqueios salvos.' : undefined,
    );
    if (done) this.saved.emit();
  }
}

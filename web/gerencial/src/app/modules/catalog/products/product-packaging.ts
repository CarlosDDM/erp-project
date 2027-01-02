import { ChangeDetectionStrategy, Component, inject, input, output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import type { Schema } from '../../../core/api/api';
import { Access } from '@erp/comum/core/access';
import { FORMATS } from '@erp/comum/core/format';
import { Session } from '@erp/comum/core/session';
import { createTask } from '@erp/comum/core/task';
import { UI } from '@erp/comum/ui';
import { Confirm } from '@erp/comum/ui/confirm';
import { ProductsService } from './products.service';

type Packaging = Schema['ProductPackagingResponse'];

/**
 * Caixas, fardos e o múltiplo de venda. Quem não usa vê só um painel pequeno com dois botões: o cadastro em si
 * não muda.
 */
@Component({
  selector: 'app-product-packaging',
  imports: [UI, FORMATS, FormsModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<ui-panel title="Caixas e múltiplos">
      @if (product().saleMultiple; as n) {
        <div class="item">
          <p>Vendido de {{ n }} em {{ n }}</p>
          <button uiButton kind="quiet" type="button" (click)="openMultiple()">
            Alterar múltiplo
          </button>
        </div>
      }
      @for (k of product().packagings ?? []; track k.id) {
        <div class="item" [class.off]="!k.isActive">
          <div>
            <p class="name">{{ k.name }}</p>
            <p class="soft">
              {{ k.units }} unidades, {{ k.price | money }}
              {{ k.ownPrice === null ? '(pelas unidades)' : '(preço próprio)' }}
              @if (k.barcode) {
                <br />Código {{ k.barcode }}
              }
              @if (!k.isActive) {
                <br />Desativada: já foi vendida e não é mais oferecida.
              }
            </p>
          </div>
          <div class="actions">
            @if (k.isActive) {
              <button
                uiButton
                kind="quiet"
                type="button"
                [attr.aria-label]="'Alterar ' + k.name"
                (click)="open(k)"
              >
                Alterar
              </button>
              <button
                uiButton
                kind="quiet"
                type="button"
                class="bad"
                [attr.aria-label]="'Remover ' + k.name"
                (click)="remove(k)"
              >
                Remover
              </button>
            } @else {
              <button
                uiButton
                kind="quiet"
                type="button"
                [attr.aria-label]="'Reativar ' + k.name"
                (click)="reactivate(k)"
              >
                Reativar
              </button>
            }
          </div>
        </div>
      }
      <div class="add">
        <button uiButton kind="secondary" type="button" (click)="open(null)">
          Adicionar caixa ou fardo
        </button>
        @if (!product().saleMultiple) {
          <button uiButton kind="quiet" type="button" (click)="openMultiple()">
            Vender em múltiplos
          </button>
        }
      </div>
    </ui-panel>

    @if (editing(); as e) {
      <ui-dialog
        [title]="e.packaging ? 'Alterar ' + e.packaging.name : 'Nova caixa ou fardo'"
        [width]="420"
        (closed)="editing.set(null)"
      >
        <form class="stack" (ngSubmit)="save()">
          <ui-field label="Nome" hint="Como aparece no PDV e no cupom: Caixa com 12."
            ><input name="name" maxlength="50" [(ngModel)]="name"
          /></ui-field>
          <ui-field label="Unidades em cada uma"
            ><ui-number testId="unidades" [decimals]="0" [(value)]="units"
          /></ui-field>
          <ui-field label="Código de barras" hint="Opcional."
            ><input name="barcode" inputmode="numeric" maxlength="20" [(ngModel)]="barcode"
          /></ui-field>
          @if (access.can('management')) {
            <ui-field label="Preço próprio" [hint]="priceHint()"
              ><ui-money testId="preco-embalagem" [(value)]="price"
            /></ui-field>
            <label class="check"
              ><input type="checkbox" name="store" [(ngModel)]="onlyStore" /> Preço só em
              {{ session.current.companyName }}</label
            >
          } @else {
            <p class="soft">O preço próprio é definido por quem tem acesso à Gestão.</p>
          }
          <button uiButton [busy]="task.busy()" [disabled]="!valid()">Salvar</button>
        </form>
      </ui-dialog>
    }

    @if (choosing()) {
      <ui-dialog title="Vender em múltiplos" [width]="400" (closed)="choosing.set(false)">
        <form class="stack" (ngSubmit)="saveMultiple()">
          <ui-field
            label="Vender de quantas em quantas unidades"
            hint="6 vende só 6, 12, 18… Deixe em branco para vender de uma em uma."
            ><ui-number testId="multiplo" [decimals]="0" [(value)]="multiple"
          /></ui-field>
          <button uiButton [busy]="task.busy()">Salvar</button>
        </form>
      </ui-dialog>
    }`,
  styles: `
    .item {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      justify-content: space-between;
      gap: 4px 12px;
      padding: 8px 0;
      border-bottom: 1px solid var(--line);
    }
    .name {
      font-weight: 600;
    }
    .off .name {
      color: var(--soft);
    }
    .actions,
    .add {
      display: flex;
      flex-wrap: wrap;
      gap: 4px 12px;
    }
    .add {
      margin-top: 12px;
    }
    button.bad {
      color: var(--red);
    }
  `,
})
export class ProductPackaging {
  readonly product = input.required<Schema['ProductResponse']>();
  readonly changed = output<void>();
  private readonly productsService = inject(ProductsService);
  private readonly confirm = inject(Confirm);
  protected readonly session = inject(Session);
  protected readonly access = inject(Access);
  protected readonly task = createTask();

  protected readonly editing = signal<{ packaging: Packaging | null } | null>(null);
  protected readonly name = signal('');
  protected readonly units = signal<number | null>(null);
  protected readonly barcode = signal('');
  protected readonly price = signal<number | null>(null);
  protected readonly onlyStore = signal(false);
  protected readonly choosing = signal(false);
  protected readonly multiple = signal<number | null>(null);

  protected valid(): boolean {
    return this.name().trim() !== '' && (this.units() ?? 0) >= 2;
  }

  protected priceHint(): string {
    const unit = this.product().currentPrice?.price;
    const units = this.units();
    const total = unit && units ? ` (${units} x ${unit.toFixed(2).replace('.', ',')})` : '';
    return `Em branco, vale o preço da unidade vezes as unidades${total}.`;
  }

  protected open(packaging: Packaging | null): void {
    this.name.set(packaging?.name ?? '');
    this.units.set(packaging?.units ?? null);
    this.barcode.set(packaging?.barcode ?? '');
    this.price.set(packaging?.ownPrice ?? null);
    this.onlyStore.set(false);
    this.editing.set({ packaging });
  }

  protected openMultiple(): void {
    this.multiple.set(this.product().saleMultiple ?? null);
    this.choosing.set(true);
  }

  protected async save(): Promise<void> {
    const current = this.editing()!.packaging;
    const productId = this.product().id;
    const body = {
      name: this.name().trim(),
      units: this.units()!,
      barcode: this.barcode().trim() || null,
    };
    const companyId = this.onlyStore() ? this.session.current.companyId : null;
    const price = this.price();

    const ok = await this.task.run(async () => {
      if (!current) {
        await this.productsService.addPackaging(productId, { ...body, price, companyId });
        return;
      }
      await this.productsService.updatePackaging(productId, current.id, {
        ...body,
        isActive: true,
      });
      // Só grava no histórico de preços quando o preço (ou o alcance dele) mudou.
      if (this.access.can('management') && (price !== current.ownPrice || companyId !== null))
        await this.productsService.setPackagingPrice(productId, current.id, { price, companyId });
    }, 'Embalagem salva.');

    if (ok) this.editing.set(null);
    // Mesmo com falha no preço, a embalagem pode ter sido gravada.
    this.changed.emit();
  }

  protected async saveMultiple(): Promise<void> {
    if (
      await this.task.run(
        () => this.productsService.setSaleMultiple(this.product().id, this.multiple()),
        'Múltiplo de venda salvo.',
      )
    ) {
      this.choosing.set(false);
      this.changed.emit();
    }
  }

  protected async remove(packaging: Packaging): Promise<void> {
    if (
      !(await this.confirm.ask({
        title: `Remover ${packaging.name}?`,
        text: 'Ela deixa de ser vendida e o código de barras fica livre. Vendas já feitas não mudam.',
        action: 'Remover embalagem',
        danger: true,
      }))
    )
      return;
    if (
      await this.task.run(
        () => this.productsService.removePackaging(this.product().id, packaging.id),
        'Embalagem removida.',
      )
    )
      this.changed.emit();
  }

  protected async reactivate(packaging: Packaging): Promise<void> {
    const { id, name, units, barcode } = packaging;
    if (
      await this.task.run(
        () =>
          this.productsService.updatePackaging(this.product().id, id, {
            name,
            units,
            barcode,
            isActive: true,
          }),
        'Embalagem reativada.',
      )
    )
      this.changed.emit();
  }
}

import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
  linkedSignal,
  output,
  signal,
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import type { Schema } from '../../../core/api/api';
import { Session } from '@erp/comum/core/session';
import { createTask } from '@erp/comum/core/task';
import { Toasts } from '@erp/comum/core/toasts';
import { PAYMENT_METHODS, PaymentMethod } from '@erp/comum/sales/payment-methods';
import { CompanySelect } from '../../../shared/stores/company-select';
import { Lookups } from '../../../shared/stores/lookups';
import { LabelPipe } from '@erp/comum/core/format';
import { UI } from '@erp/comum/ui';
import { ChannelsService } from './channels.service';
import { CopyField } from './copy-field';
import { CHANNEL_TYPES } from '../labels';

interface Row {
  code: string;
  method: PaymentMethod;
}

/** Os códigos mais comuns no WooCommerce, já preenchidos em um canal novo. */
const COMMON: Row[] = [
  { code: 'pix', method: 'Pix' },
  { code: 'cod', method: 'Cash' },
];

@Component({
  selector: 'app-channel-form',
  imports: [UI, FormsModule, CompanySelect, CopyField, LabelPipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<form class="stack" (ngSubmit)="save()">
      <div class="grid">
        <ui-field label="Nome"
          ><input name="name" maxlength="60" [ngModel]="name()" (ngModelChange)="name.set($event)"
        /></ui-field>
        <ui-field label="Tipo"
          ><select name="type" [ngModel]="type()" (ngModelChange)="type.set($event)">
            @for (t of typeList; track t[0]) {
              <option [ngValue]="t[0]">{{ t[1] }}</option>
            }
          </select></ui-field
        >
        <ui-field label="Loja que atende" hint="Preço, saldo e bloqueios são os dela."
          ><app-company-select [(value)]="company"
        /></ui-field>
        <ui-field label="Responsável pelas vendas"
          ><select name="user" [ngModel]="user()" (ngModelChange)="user.set($event)">
            @for (u of users.data(); track u.id) {
              <option [ngValue]="u.id">{{ u.name }}</option>
            }
          </select></ui-field
        >
      </div>

      <fieldset>
        <legend>Formas de pagamento</legend>
        <p class="soft">
          O código é o que o canal manda (no WooCommerce, o identificador do meio de pagamento, como
          <code>pix</code>, <code>bacs</code> ou <code>cod</code>).
        </p>
        @for (row of payments(); track $index) {
          <div class="line">
            <input
              [name]="'code' + $index"
              maxlength="60"
              [attr.aria-label]="'Código do pagamento ' + ($index + 1)"
              placeholder="Código no canal"
              [ngModel]="row.code"
              (ngModelChange)="change($index, { code: $event })"
            />
            <select
              [name]="'method' + $index"
              [attr.aria-label]="'Forma do pagamento ' + ($index + 1)"
              [ngModel]="row.method"
              (ngModelChange)="change($index, { method: $event })"
            >
              @for (m of methods; track m) {
                <option [ngValue]="m">{{ m | label }}</option>
              }
            </select>
            <button
              uiButton
              kind="quiet"
              type="button"
              [attr.aria-label]="'Retirar o pagamento ' + ($index + 1)"
              (click)="remove($index)"
            >
              Retirar
            </button>
          </div>
        }
        <button uiButton kind="secondary" type="button" (click)="add()">Adicionar código</button>
      </fieldset>

      <button uiButton [busy]="task.busy()" [disabled]="!complete()">Salvar canal</button>
    </form>

    @if (channel(); as c) {
      <section class="stack webhook">
        <h3>WooCommerce</h3>
        <app-copy-field label="Endereço de entrega do webhook" [value]="webhook()" />
        <form class="stack" (ngSubmit)="saveSecret()">
          <ui-field
            label="Segredo do webhook"
            [hint]="
              c.hasWebhookSecret
                ? 'Já há um segredo guardado. Preencha só para trocar: ele não pode ser lido de volta.'
                : 'Use o mesmo texto no campo Segredo do webhook, no WooCommerce.'
            "
            ><input
              name="secret"
              autocomplete="off"
              maxlength="200"
              [ngModel]="secret()"
              (ngModelChange)="secret.set($event)"
          /></ui-field>
          <div class="row">
            <button uiButton kind="secondary" type="button" (click)="generate()">
              Gerar um segredo
            </button>
            @if (secret()) {
              <button uiButton kind="secondary" type="button" (click)="copy()">
                Copiar o segredo
              </button>
            }
            <button
              uiButton
              kind="secondary"
              [busy]="task.busy()"
              [disabled]="secret().trim().length < 16"
            >
              Guardar o segredo
            </button>
          </div>
        </form>
      </section>
    }`,
  styles: `
    fieldset {
      display: grid;
      gap: 10px;
      justify-items: start;
      margin: 0;
      padding: 0;
      border: 0;
    }
    legend {
      margin-bottom: 4px;
      font-weight: 600;
    }
    .line {
      display: grid;
      grid-template-columns: minmax(0, 1fr) minmax(0, 1fr) auto;
      gap: 8px;
      width: 100%;
    }
    .webhook {
      margin-top: 24px;
      padding-top: 20px;
      border-top: 1px solid var(--line);
    }
    @media (max-width: 600px) {
      .line {
        grid-template-columns: minmax(0, 1fr) auto;
      }
      .line input {
        grid-column: 1 / -1;
      }
    }
  `,
})
export class ChannelForm {
  readonly channel = input<Schema['ChannelResponse'] | null>(null);
  /** Devolve a chave quando o canal acabou de ser criado. */
  readonly saved = output<string | null>();
  private readonly service = inject(ChannelsService);
  private readonly session = inject(Session);
  private readonly toasts = inject(Toasts);
  protected readonly task = createTask();
  protected readonly users = inject(Lookups).users();
  protected readonly methods = PAYMENT_METHODS;
  protected readonly typeList = Object.entries(CHANNEL_TYPES) as [Schema['ChannelType'], string][];

  protected readonly name = linkedSignal(() => this.channel()?.name ?? '');
  protected readonly type = linkedSignal<Schema['ChannelType']>(
    () => this.channel()?.type ?? 'Ecommerce',
  );
  protected readonly company = linkedSignal<number | null>(
    () => this.channel()?.companyId ?? this.session.current.companyId,
  );
  protected readonly user = linkedSignal(
    () => this.channel()?.userId ?? this.session.current.userId,
  );
  protected readonly payments = linkedSignal<Row[]>(
    () =>
      this.channel()?.payments.map((p) => ({ code: p.externalCode, method: p.method })) ?? COMMON,
  );
  protected readonly secret = signal('');
  protected readonly complete = computed(
    () =>
      this.name().trim() !== '' &&
      this.company() !== null &&
      this.payments().every((p) => p.code.trim()),
  );
  /** O endereço público é o mesmo por onde esta tela foi aberta. */
  protected readonly webhook = computed(
    () => new URL(`api/integracao/woocommerce/${this.channel()?.publicId}`, document.baseURI).href,
  );

  protected add(): void {
    this.payments.update((rows) => [...rows, { code: '', method: 'CreditCard' }]);
  }

  protected remove(index: number): void {
    this.payments.update((rows) => rows.filter((_, i) => i !== index));
  }

  protected change(index: number, value: Partial<Row>): void {
    this.payments.update((rows) => rows.map((r, i) => (i === index ? { ...r, ...value } : r)));
  }

  protected async copy(): Promise<void> {
    try {
      await navigator.clipboard.writeText(this.secret().trim());
      this.toasts.ok('Copiado.');
    } catch {
      this.toasts.error('O navegador não deixou copiar. Selecione o texto e copie.');
    }
  }

  protected generate(): void {
    const bytes = crypto.getRandomValues(new Uint8Array(24));
    this.secret.set(Array.from(bytes, (b) => b.toString(16).padStart(2, '0')).join(''));
  }

  protected async save(): Promise<void> {
    if (!this.complete() || this.task.busy()) return;
    const body = {
      name: this.name().trim(),
      type: this.type(),
      companyId: this.company()!,
      userId: this.user(),
      payments: this.payments().map((p) => ({ externalCode: p.code.trim(), method: p.method })),
    };
    const id = this.channel()?.id;
    let key: string | null = null;
    const ok = await this.task.run(async () => {
      const saved = await (id ? this.service.update(id, body) : this.service.create(body));
      key = saved.apiKey;
    }, 'Canal salvo.');
    if (ok) this.saved.emit(key);
  }

  protected async saveSecret(): Promise<void> {
    const secret = this.secret().trim();
    if (secret.length < 16) return;
    if (
      await this.task.run(
        () => this.service.setSecret(this.channel()!.id, secret),
        'Segredo guardado.',
      )
    )
      this.saved.emit(null);
  }
}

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
import { FORMATS } from '@erp/comum/core/format';
import { createTask } from '@erp/comum/core/task';
import { UI } from '@erp/comum/ui';
import { CompaniesService } from './companies.service';

const BLANK = {
  street: '',
  number: '',
  complement: '',
  district: '',
  city: '',
  cityIbgeCode: '',
  state: '',
  zipCode: '',
};
type AddressKey = keyof typeof BLANK;

const fields: { key: AddressKey; label: string; max: number }[] = [
  { key: 'zipCode', label: 'CEP', max: 9 },
  { key: 'street', label: 'Rua', max: 150 },
  { key: 'number', label: 'Número', max: 20 },
  { key: 'complement', label: 'Complemento (opcional)', max: 100 },
  { key: 'district', label: 'Bairro', max: 100 },
  { key: 'city', label: 'Cidade', max: 100 },
  { key: 'state', label: 'Estado (sigla)', max: 2 },
  { key: 'cityIbgeCode', label: 'Código IBGE da cidade', max: 7 },
];

/** Dados que a nota fiscal vai exigir. */
@Component({
  selector: 'app-company-fiscal-form',
  imports: [UI, FORMATS, FormsModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<form class="stack" (ngSubmit)="save()">
    <div class="grid">
      <ui-field class="wide" label="Razão social"
        ><input name="legal" maxlength="150" [(ngModel)]="legalName" /></ui-field
      ><ui-field label="Inscrição estadual" hint="Número ou ISENTO."
        ><input name="ie" maxlength="20" [(ngModel)]="registration"
      /></ui-field>
      <ui-field label="Regime tributário"
        ><select name="regime" [(ngModel)]="regime">
          @for (r of regimes; track r) {
            <option [ngValue]="r">{{ r | label }}</option>
          }
        </select></ui-field
      >
      @for (a of fields; track a.key) {
        <ui-field [label]="a.label"
          ><input
            [name]="a.key"
            [maxlength]="a.max"
            [ngModel]="address()[a.key]"
            (ngModelChange)="set(a.key, $event)"
        /></ui-field>
      }
    </div>
    <button uiButton [busy]="task.busy()" [disabled]="!valid()">Salvar dados fiscais</button>
  </form>`,
})
export class CompanyFiscalForm {
  readonly company = input.required<Schema['CompanyResponse']>();
  readonly saved = output<void>();
  private readonly companiesService = inject(CompaniesService);
  protected readonly task = createTask();
  protected readonly fields = fields;
  protected readonly regimes: Schema['TaxRegime'][] = [
    'SimplesNacional',
    'SimplesNacionalExcessoSublimite',
    'RegimeNormal',
    'Mei',
  ];
  protected readonly legalName = linkedSignal(() => this.company().legalName ?? '');
  protected readonly registration = linkedSignal(() => this.company().stateRegistration ?? '');
  protected readonly regime = linkedSignal<Schema['TaxRegime']>(
    () => this.company().taxRegime ?? 'SimplesNacional',
  );
  protected readonly address = linkedSignal(() => {
    const a = this.company().address;
    return a ? { ...a, complement: a.complement ?? '' } : BLANK;
  });
  protected readonly valid = computed(
    () =>
      this.legalName().trim() !== '' &&
      fields.every((f) => f.key === 'complement' || this.address()[f.key].trim() !== ''),
  );

  protected set(key: AddressKey, value: string): void {
    this.address.update((a) => ({ ...a, [key]: value }));
  }

  protected async save(): Promise<void> {
    const body = {
      legalName: this.legalName().trim(),
      stateRegistration: this.registration().trim() || null,
      taxRegime: this.regime(),
      address: { ...this.address(), complement: this.address().complement.trim() || null },
    };
    if (
      await this.task.run(
        () => this.companiesService.setFiscalData(this.company().id, body),
        'Dados fiscais salvos.',
      )
    )
      this.saved.emit();
  }
}

import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Api, Schema } from '../core/api/api';
import { FORMATS } from '../core/format';
import { load } from '../core/load';
import { createTask } from '../core/task';
import { Lookups } from '../shared/lookups';
import { UI } from '../ui';

type Company = Schema['CompanyResponse'];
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

@Component({
  selector: 'app-companies',
  imports: [UI, FORMATS, FormsModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<ui-page-header title="Lojas"
      ><button uiButton type="button" (click)="open(null)">Nova loja</button></ui-page-header
    >
    <label class="check"
      ><input type="checkbox" [(ngModel)]="disabled" /> Mostrar desabilitadas</label
    >
    <ui-load [of]="companies">
      @if (companies.data(); as list) {
        <div class="scroll">
          <table>
            <thead>
              <tr>
                <th>Nome</th>
                <th>Tipo</th>
                <th>Matriz</th>
                <th>CNPJ</th>
                <th>Dados fiscais</th>
                <th><span class="soft">Ações</span></th>
              </tr>
            </thead>
            <tbody>
              @for (c of list.items; track c.id) {
                <tr>
                  <td class="strong">
                    {{ c.name }}
                    @if (c.isDisabled) {
                      <ui-badge value="Desabilitado" />
                    }
                  </td>
                  <td>{{ c.type | label }}</td>
                  <td>{{ nameOf(c.parentCompanyId) }}</td>
                  <td>{{ c.cnpj ?? '–' }}</td>
                  <td>{{ c.legalName ? 'Preenchidos' : 'Faltando' }}</td>
                  <td class="num">
                    <button
                      uiButton
                      kind="quiet"
                      type="button"
                      [attr.aria-label]="'Editar ' + c.name"
                      (click)="open(c)"
                    >
                      Editar</button
                    ><button
                      uiButton
                      kind="quiet"
                      type="button"
                      [attr.aria-label]="'Dados fiscais de ' + c.name"
                      (click)="openFiscal(c)"
                    >
                      Dados fiscais</button
                    ><button
                      uiButton
                      kind="quiet"
                      type="button"
                      [attr.aria-label]="(c.isDisabled ? 'Habilitar ' : 'Desabilitar ') + c.name"
                      (click)="toggle(c)"
                    >
                      {{ c.isDisabled ? 'Habilitar' : 'Desabilitar' }}
                    </button>
                  </td>
                </tr>
              }
            </tbody>
          </table>
        </div>
        <ui-pagination [total]="list.totalCount" [size]="size" [(page)]="page" />
      }
    </ui-load>
    @if (form() === 'dados') {
      <ui-dialog [title]="current()?.name ?? 'Nova loja'" [width]="460" (closed)="form.set(null)"
        ><form class="stack" (ngSubmit)="save()">
          <ui-field label="Nome"><input name="name" maxlength="100" [(ngModel)]="name" /></ui-field
          ><ui-field label="Tipo"
            ><select name="type" [(ngModel)]="type">
              <option value="Matriz">Matriz</option>
              <option value="Filial">Filial</option>
            </select></ui-field
          >
          @if (type() === 'Filial') {
            <ui-field label="Matriz"
              ><select name="parent" [(ngModel)]="parent">
                @for (m of heads(); track m.id) {
                  <option [ngValue]="m.id">{{ m.name }}</option>
                }
              </select></ui-field
            >
          }
          <ui-field label="CNPJ"><input name="cnpj" maxlength="18" [(ngModel)]="cnpj" /></ui-field
          ><button
            uiButton
            [busy]="task.busy()"
            [disabled]="!name().trim() || (type() === 'Filial' && !parent())"
          >
            Salvar loja
          </button>
        </form></ui-dialog
      >
    }
    @if (form() === 'fiscal') {
      <ui-dialog
        [title]="'Dados fiscais de ' + current()!.name"
        [width]="680"
        (closed)="form.set(null)"
        ><form class="stack" (ngSubmit)="saveFiscal()">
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
                  (ngModelChange)="setAddress(a.key, $event)"
              /></ui-field>
            }
          </div>
          <button uiButton [busy]="task.busy()" [disabled]="!fiscalReady()">
            Salvar dados fiscais
          </button>
        </form></ui-dialog
      >
    }`,
})
export class Companies {
  private readonly api = inject(Api);
  private readonly lookups = inject(Lookups);
  protected readonly task = createTask();
  protected readonly size = 30;
  protected readonly page = signal(1);
  protected readonly disabled = signal(false);
  protected readonly active = this.lookups.companies();
  protected readonly companies = load(
    () => ({ IncludeDisabled: this.disabled(), Page: this.page(), PageSize: this.size }),
    (query) => this.api.get('/api/Company', { query }),
  );
  protected readonly heads = computed(() =>
    (this.active.data() ?? []).filter((c) => c.type === 'Matriz' && c.id !== this.current()?.id),
  );
  protected readonly regimes: Schema['TaxRegime'][] = [
    'SimplesNacional',
    'SimplesNacionalExcessoSublimite',
    'RegimeNormal',
    'Mei',
  ];
  protected readonly fields: { key: keyof typeof BLANK; label: string; max: number }[] = [
    { key: 'zipCode', label: 'CEP', max: 9 },
    { key: 'street', label: 'Rua', max: 150 },
    { key: 'number', label: 'Número', max: 20 },
    { key: 'complement', label: 'Complemento (opcional)', max: 100 },
    { key: 'district', label: 'Bairro', max: 100 },
    { key: 'city', label: 'Cidade', max: 100 },
    { key: 'state', label: 'Estado (sigla)', max: 2 },
    { key: 'cityIbgeCode', label: 'Código IBGE da cidade', max: 7 },
  ];

  protected readonly form = signal<'dados' | 'fiscal' | null>(null);
  protected readonly current = signal<Company | null>(null);
  protected readonly name = signal('');
  protected readonly type = signal<Schema['CompanyType']>('Filial');
  protected readonly parent = signal<number | null>(null);
  protected readonly cnpj = signal('');
  protected readonly legalName = signal('');
  protected readonly registration = signal('');
  protected readonly regime = signal<Schema['TaxRegime']>('SimplesNacional');
  protected readonly address = signal(BLANK);
  protected readonly fiscalReady = computed(
    () =>
      this.legalName().trim() &&
      this.fields.every((f) => f.key === 'complement' || this.address()[f.key].trim()),
  );

  protected nameOf(id: number | null): string {
    return (this.active.data() ?? []).find((c) => c.id === id)?.name ?? '–';
  }
  protected setAddress(key: keyof typeof BLANK, value: string): void {
    this.address.update((a) => ({ ...a, [key]: value }));
  }

  protected open(c: Company | null): void {
    this.current.set(c);
    this.name.set(c?.name ?? '');
    this.type.set(c?.type ?? 'Filial');
    this.parent.set(c?.parentCompanyId ?? this.heads()[0]?.id ?? null);
    this.cnpj.set(c?.cnpj ?? '');
    this.form.set('dados');
  }

  protected openFiscal(c: Company): void {
    this.current.set(c);
    this.legalName.set(c.legalName ?? '');
    this.registration.set(c.stateRegistration ?? '');
    this.regime.set(c.taxRegime ?? 'SimplesNacional');
    this.address.set(c.address ? { ...c.address, complement: c.address.complement ?? '' } : BLANK);
    this.form.set('fiscal');
  }

  protected async save(): Promise<void> {
    const body = {
      name: this.name().trim(),
      type: this.type(),
      cnpj: this.cnpj().trim() || null,
      parentCompanyId: this.type() === 'Filial' ? this.parent() : null,
    };
    const id = this.current()?.id;
    this.finish(
      await this.task.run(
        () =>
          id
            ? this.api.put('/api/Company/{id}', { path: { id }, body })
            : this.api.post('/api/Company', { body }),
        'Loja salva.',
      ),
    );
  }

  protected async saveFiscal(): Promise<void> {
    const body = {
      legalName: this.legalName().trim(),
      stateRegistration: this.registration().trim() || null,
      taxRegime: this.regime(),
      address: { ...this.address(), complement: this.address().complement.trim() || null },
    };
    this.finish(
      await this.task.run(
        () =>
          this.api.put('/api/Company/{id}/fiscal-data', { path: { id: this.current()!.id }, body }),
        'Dados fiscais salvos.',
      ),
    );
  }

  protected async toggle(c: Company): Promise<void> {
    const path = { id: c.id };
    this.finish(
      await this.task.run(
        () =>
          c.isDisabled
            ? this.api.patch('/api/Company/{id}/enable', { path })
            : this.api.patch('/api/Company/{id}/disable', { path }),
        c.isDisabled ? 'Loja habilitada.' : 'Loja desabilitada.',
      ),
    );
  }

  private finish(ok: boolean): void {
    if (ok) {
      this.form.set(null);
      this.companies.reload();
      this.lookups.refresh('companies');
    }
  }
}

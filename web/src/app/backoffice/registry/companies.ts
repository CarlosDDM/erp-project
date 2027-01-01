import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import type { Schema } from '../../core/api/api';
import { FORMATS } from '../../core/format';
import { load } from '../../core/load';
import { createTask } from '../../core/task';
import { Lookups } from '../../shared/stores/lookups';
import { UI } from '../../ui';
import { CompaniesService } from './companies.service';
import { CompanyFiscalForm } from './company-fiscal-form';
import { CompanyForm } from './company-form';

type Company = Schema['CompanyResponse'];

@Component({
  selector: 'app-companies',
  imports: [UI, FORMATS, FormsModule, CompanyForm, CompanyFiscalForm],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<ui-page-header title="Lojas"
      ><button uiButton type="button" (click)="editing.set({ company: null })">
        Nova loja
      </button></ui-page-header
    >
    <ui-panel
      ><label class="check"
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
                        (click)="editing.set({ company: c })"
                      >
                        Editar</button
                      ><button
                        uiButton
                        kind="quiet"
                        type="button"
                        [attr.aria-label]="'Dados fiscais de ' + c.name"
                        (click)="fiscal.set(c)"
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
        }</ui-load
    ></ui-panel>
    @if (editing(); as e) {
      <ui-dialog [title]="e.company?.name ?? 'Nova loja'" [width]="460" (closed)="editing.set(null)"
        ><app-company-form [company]="e.company" (saved)="refresh()"
      /></ui-dialog>
    }
    @if (fiscal(); as c) {
      <ui-dialog [title]="'Dados fiscais de ' + c.name" [width]="680" (closed)="fiscal.set(null)"
        ><app-company-fiscal-form [company]="c" (saved)="refresh()"
      /></ui-dialog>
    }`,
})
export class Companies {
  private readonly companiesService = inject(CompaniesService);
  private readonly lookups = inject(Lookups);
  private readonly active = this.lookups.companies();
  private readonly task = createTask();
  protected readonly size = 30;
  protected readonly page = signal(1);
  protected readonly disabled = signal(false);
  protected readonly editing = signal<{ company: Company | null } | null>(null);
  protected readonly fiscal = signal<Company | null>(null);
  protected readonly companies = load(
    () => ({ IncludeDisabled: this.disabled(), Page: this.page(), PageSize: this.size }),
    (query) => this.companiesService.list(query),
  );

  protected nameOf(id: number | null): string {
    return (this.active.data() ?? []).find((c) => c.id === id)?.name ?? '–';
  }

  protected async toggle(c: Company): Promise<void> {
    if (
      await this.task.run(
        () =>
          c.isDisabled ? this.companiesService.enable(c.id) : this.companiesService.disable(c.id),
        c.isDisabled ? 'Loja habilitada.' : 'Loja desabilitada.',
      )
    )
      this.refresh();
  }

  protected refresh(): void {
    this.editing.set(null);
    this.fiscal.set(null);
    this.companies.reload();
    this.lookups.refresh('companies');
  }
}

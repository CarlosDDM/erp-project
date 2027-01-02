import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import type { Schema } from '../../../core/api/api';
import { FORMATS } from '@erp/comum/core/format';
import { load } from '@erp/comum/core/load';
import { createTask } from '@erp/comum/core/task';
import { Lookups } from '../../../shared/stores/lookups';
import { UI } from '@erp/comum/ui';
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
    <ui-filters
      ><label class="check"
        ><input type="checkbox" [ngModel]="disabled()" (ngModelChange)="disabled.set($event)" />
        Mostrar inativas</label
      ></ui-filters
    >
    <ui-load [of]="companies">
      @if (companies.data(); as list) {
        <div class="box">
          <table class="list">
            <thead>
              <tr>
                <th>Nome</th>
                <th>Tipo</th>
                <th>Matriz</th>
                <th>CNPJ</th>
                <th>Dados fiscais</th>
                <th>Situação</th>
                <th><span class="sr-only">Ações</span></th>
              </tr>
            </thead>
            <tbody>
              @for (c of list.items; track c.id) {
                <tr uiRow>
                  <th class="m-title">
                    <button
                      type="button"
                      class="link"
                      data-open
                      (click)="editing.set({ company: c })"
                    >
                      {{ c.name }}
                    </button>
                  </th>
                  <td class="m-sub">{{ c.type | label }}</td>
                  <td data-label="Matriz" [class.m-hide]="!c.parentCompanyId">
                    {{ nameOf(c.parentCompanyId) }}
                  </td>
                  <td data-label="CNPJ">{{ c.cnpj ?? '–' }}</td>
                  <td data-label="Dados fiscais">{{ c.legalName ? 'Preenchidos' : 'Faltando' }}</td>
                  <td class="m-tag">
                    @if (c.isDisabled) {
                      <ui-badge text="Inativa" />
                    }
                  </td>
                  <td class="num m-menu">
                    <ui-menu [label]="'Mais ações de ' + c.name">
                      <button role="menuitem" type="button" (click)="editing.set({ company: c })">
                        Editar
                      </button>
                      <button role="menuitem" type="button" (click)="fiscal.set(c)">
                        Dados fiscais
                      </button>
                      <button role="menuitem" type="button" (click)="toggle(c)">
                        {{ c.isDisabled ? 'Ativar' : 'Desativar' }}
                      </button>
                    </ui-menu>
                  </td>
                </tr>
              }
            </tbody>
          </table>
        </div>
        <ui-pagination [total]="list.totalCount" [size]="size" [(page)]="page" />
      }
    </ui-load>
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
        c.isDisabled ? 'Loja ativada.' : 'Loja desativada.',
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

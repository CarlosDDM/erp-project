import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
  linkedSignal,
} from '@angular/core';
import { Router } from '@angular/router';
import type { Schema } from '../../../core/api/api';
import { load } from '@erp/comum/core/load';
import { UI } from '@erp/comum/ui';
import { ReceiptForm } from './receipt-form';
import { ReceiptView } from './receipt-view';
import { ReceiptsService } from './receipts.service';

type Receipt = Schema['ReceiptResponse'];

/** Uma entrada: o lançamento enquanto é rascunho, e depois o acompanhamento dela. */
@Component({
  selector: 'app-receipt-page',
  imports: [UI, ReceiptForm, ReceiptView],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `@if (id() === undefined) {
      <app-receipt-form [receipt]="null" (changed)="show($event)" />
    } @else {
      <ui-load [of]="found">
        @if (current(); as r) {
          @if (r.status === 'Draft') {
            <app-receipt-form [receipt]="r" (changed)="show($event)" />
          } @else {
            <app-receipt-view [receipt]="r" (changed)="show($event)" (stale)="found.reload()" />
          }
        }
      </ui-load>
    }`,
})
export class ReceiptPage {
  readonly id = input<string>();
  private readonly receiptsService = inject(ReceiptsService);
  private readonly router = inject(Router);
  protected readonly found = load(
    () => (this.id() === undefined ? undefined : Number(this.id())),
    (id) => this.receiptsService.find(id),
  );
  private readonly saved = linkedSignal(() => this.found.data());
  protected readonly current = computed(() => this.saved());

  protected show(receipt: Receipt): void {
    if (this.id() === undefined)
      void this.router.navigate(['/estoque/entradas', receipt.id], { replaceUrl: true });
    else this.saved.set(receipt);
  }
}

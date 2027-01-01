import { CashWrites } from './cash-writes.store';
import { CashRegisterService } from './cash-register.service';
import { SaleService } from './sale.service';
import { ShelfService } from './shelf.service';

/** Existem só dentro desta área: a outra não consegue injetá-los. */
export const PDV_SERVICES = [CashRegisterService, CashWrites, SaleService, ShelfService];

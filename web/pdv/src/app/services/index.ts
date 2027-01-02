import { CashRegisterService } from './cash-register.service';
import { SaleService } from './sale.service';
import { ShelfService } from './shelf.service';

/**
 * Existem só dentro desta área: a outra não consegue injetá-los. As gravações do caixa (CashWrites) nascem
 * com a moldura, uma vez por entrada de operador.
 */
export const PDV_SERVICES = [CashRegisterService, SaleService, ShelfService];

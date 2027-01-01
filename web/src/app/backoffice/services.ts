import { ProductsService } from './catalog/products.service';
import { CategoriesService } from './catalog/categories.service';
import { PricingService } from './catalog/pricing.service';
import { StockService } from './stock/stock.service';
import { PurchasesService } from './stock/purchases.service';
import { TransfersService } from './stock/transfers.service';
import { SuppliersService } from './stock/suppliers.service';
import { CashSessionsService } from './sales/cash-sessions.service';
import { ReportsService } from './reports/reports.service';
import { CompaniesService } from './registry/companies.service';
import { UsersService } from './registry/users.service';
import { RolesService } from './registry/roles.service';

/** Existem só dentro desta área: a outra não consegue injetá-los. */
export const BACKOFFICE_SERVICES = [
  ProductsService,
  CategoriesService,
  PricingService,
  StockService,
  PurchasesService,
  TransfersService,
  SuppliersService,
  CashSessionsService,
  ReportsService,
  CompaniesService,
  UsersService,
  RolesService,
];

import { Badge } from './badge';
import { Button } from './button';
import { Dialog } from './dialog';
import { Empty } from './empty';
import { Field } from './field';
import { LoadState } from './load-state';
import { MoneyInput } from './money-input';
import { NumberInput } from './number-input';
import { PageHeader } from './page-header';
import { Pagination } from './pagination';

/** Componentes presentes em quase toda tela. Os demais são importados onde são usados. */
export const UI = [
  Badge,
  Button,
  Dialog,
  Empty,
  Field,
  LoadState,
  MoneyInput,
  NumberInput,
  PageHeader,
  Pagination,
] as const;

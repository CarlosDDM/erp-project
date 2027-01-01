import { Badge } from './badge';
import { Button } from './button';
import { Dialog } from './dialog';
import { Empty } from './empty';
import { Field } from './field';
import { Filters } from './filters';
import { Icon } from './icon';
import { LoadState } from './load-state';
import { Menu } from './menu';
import { MoneyInput } from './money-input';
import { NumberInput } from './number-input';
import { PageHeader } from './page-header';
import { Pagination } from './pagination';
import { Panel } from './panel';
import { Row } from './row';
import { Search } from './search';

/** Componentes presentes em quase toda tela. Os demais são importados onde são usados. */
export const UI = [
  Badge,
  Button,
  Dialog,
  Empty,
  Field,
  Filters,
  Icon,
  LoadState,
  Menu,
  MoneyInput,
  NumberInput,
  PageHeader,
  Pagination,
  Panel,
  Row,
  Search,
] as const;

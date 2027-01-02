// Pelo nome do pacote, e não por './badge': o compilador do Angular escreve o import de cada componente com o
// caminho que está aqui. Passando por um índice, o que só se usa depois iria junto no pacote da abertura.
import { Badge } from '@erp/comum/ui/badge';
import { Button } from '@erp/comum/ui/button';
import { Dialog } from '@erp/comum/ui/dialog';
import { Empty } from '@erp/comum/ui/empty';
import { Field } from '@erp/comum/ui/field';
import { Filters } from '@erp/comum/ui/filters';
import { Icon } from '@erp/comum/ui/icon';
import { LoadState } from '@erp/comum/ui/load-state';
import { Menu } from '@erp/comum/ui/menu';
import { MoneyInput } from '@erp/comum/ui/money-input';
import { NumberInput } from '@erp/comum/ui/number-input';
import { PageHeader } from '@erp/comum/ui/page-header';
import { Pagination } from '@erp/comum/ui/pagination';
import { Panel } from '@erp/comum/ui/panel';
import { Row } from '@erp/comum/ui/row';
import { Search } from '@erp/comum/ui/search';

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

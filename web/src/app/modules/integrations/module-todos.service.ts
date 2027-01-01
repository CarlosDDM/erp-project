import { map } from 'rxjs';
import { inboundTodos } from '../../shared/todo/rules';
import status from './module-status.service';

export default () => status().pipe(map((s) => inboundTodos(s?.count, true)));

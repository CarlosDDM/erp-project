import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { ConfirmDialog } from '../ui/confirm';
import { ToastList } from '../ui/toast-list';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, ConfirmDialog, ToastList],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: '<router-outlet /><ui-confirm /><ui-toasts />',
})
export class App {}

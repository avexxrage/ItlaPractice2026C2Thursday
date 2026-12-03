import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { Api } from '../../core/api';
import { AuthService } from '../../core/auth.service';
import { TranslatePipe } from '../../core/i18n/translate.pipe';
import { TranslateService } from '../../core/i18n/translate.service';
import { ToastService } from '../../core/toast.service';
import { DialogService } from '../../shared/dialog.service';
import { Icon } from '../../shared/icon';
import { PageHead } from '../../shared/ui';

/** Eliminación de la cuenta desde la app (requisito de Google Play). */
@Component({
  selector: 'app-delete-account',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [FormsModule, Icon, PageHead, TranslatePipe],
  template: `
    <div class="page narrow">
      <app-page-head [title]="'delete.title' | t" back="/cuenta" />
      <div class="notice danger"><app-icon name="alert" /><span>{{ 'delete.warning' | t }}</span></div>
      <ul class="muted list-text">
        <li>{{ 'delete.item1' | t }}</li>
        <li>{{ 'delete.item2' | t }}</li>
        <li>{{ 'delete.item3' | t }}</li>
      </ul>
      <form class="stack" (ngSubmit)="submit()">
        <div class="field">
          <label for="password">{{ 'delete.password' | t }}</label>
          <input id="password" name="password" type="password" autocomplete="current-password" [(ngModel)]="password" required />
        </div>
        @if (error()) {
          <p class="form-error" role="alert">{{ error() }}</p>
        }
        <button type="submit" class="btn danger block" [disabled]="busy() || !password">
          @if (busy()) {
            <span class="spinner"></span>
          }
          {{ 'delete.confirm' | t }}
        </button>
      </form>
    </div>
  `,
  styles: `
    .list-text { padding-left: 20px; margin: 16px 0 24px; display: flex; flex-direction: column; gap: 6px; }
  `,
})
export class DeleteAccountPage {
  private readonly api = inject(Api);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly toast = inject(ToastService);
  private readonly dialog = inject(DialogService);
  private readonly i18n = inject(TranslateService);
  protected password = '';
  protected readonly busy = signal(false);
  protected readonly error = signal<string | null>(null);

  protected async submit(): Promise<void> {
    const ok = await this.dialog.confirm({
      title: this.i18n.t('delete.sureTitle'),
      message: this.i18n.t('delete.sureText'),
      confirmText: this.i18n.t('delete.confirm'),
      danger: true,
    });
    if (!ok) {
      return;
    }

    this.busy.set(true);
    this.error.set(null);
    try {
      await this.api.post('api/me/delete', { password: this.password });
      await this.auth.clear();
      this.toast.success(this.i18n.t('delete.done'));
      await this.router.navigateByUrl('/', { replaceUrl: true });
    } catch (error) {
      this.error.set(this.toast.messageOf(error));
    } finally {
      this.busy.set(false);
    }
  }
}

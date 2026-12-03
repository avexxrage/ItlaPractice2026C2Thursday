import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Api } from '../../core/api';
import { AuthService } from '../../core/auth.service';
import { DrDatePipe } from '../../core/format';
import { TranslatePipe } from '../../core/i18n/translate.pipe';
import { TranslateService } from '../../core/i18n/translate.service';
import { TeamMember } from '../../core/models';
import { ToastService } from '../../core/toast.service';
import { DialogService } from '../../shared/dialog.service';
import { Icon } from '../../shared/icon';
import { PageHead } from '../../shared/ui';

/** Equipo de un rent-a-car: empleados que pueden gestionar la flota. */
@Component({
  selector: 'app-host-team',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [FormsModule, Icon, PageHead, TranslatePipe, DrDatePipe],
  template: `
    <div class="page narrow">
      <app-page-head [title]="'host.nav.team' | t" back="/anfitrion" />
      <p class="muted">{{ 'host.team.intro' | t }}</p>

      <form class="add row" (ngSubmit)="add()">
        <div class="field grow">
          <label for="email" class="sr-only">{{ 'auth.email' | t }}</label>
          <input id="email" name="email" type="email" inputmode="email" [(ngModel)]="email" [placeholder]="'host.team.emailPlaceholder' | t" />
        </div>
        <button type="submit" class="btn" [disabled]="busy() || !email.trim()"><app-icon name="plus" [size]="18" />{{ 'host.team.add' | t }}</button>
      </form>
      <p class="tiny muted">{{ 'host.team.note' | t }}</p>

      <div class="list members">
        @for (m of members(); track m.userId) {
          <div class="list-item">
            <div class="avatar">{{ m.fullName.charAt(0) }}</div>
            <div class="grow">
              <p class="bold">{{ m.fullName }} @if (m.isOwner) {<span class="badge brand">{{ 'host.team.owner' | t }}</span>}</p>
              <p class="small muted ellipsis">{{ m.email }} · {{ 'host.team.since' | t: { date: (m.addedAt | drDate: 'short') } }}</p>
            </div>
            @if (!m.isOwner && m.userId !== auth.user()?.id) {
              <button type="button" class="icon-btn" (click)="remove(m)" [attr.aria-label]="'common.remove' | t"><app-icon name="trash" /></button>
            }
          </div>
        }
      </div>
    </div>
  `,
  styles: `
    .add { margin-top: 16px; align-items: flex-end; }
    .members { margin-top: 16px; }
    .avatar { width: 40px; height: 40px; border-radius: 50%; background: var(--brand-soft); color: var(--brand); display: grid; place-items: center; font-weight: 700; flex-shrink: 0; }
    .badge { margin-left: 6px; }
  `,
})
export class HostTeamPage {
  private readonly api = inject(Api);
  private readonly toast = inject(ToastService);
  private readonly dialog = inject(DialogService);
  private readonly i18n = inject(TranslateService);
  protected readonly auth = inject(AuthService);
  protected readonly members = signal<TeamMember[]>([]);
  protected readonly busy = signal(false);
  protected email = '';

  constructor() {
    void this.load();
  }

  protected async add(): Promise<void> {
    this.busy.set(true);
    try {
      await this.api.post<TeamMember>('api/host/team', { email: this.email.trim() });
      this.email = '';
      this.toast.success(this.i18n.t('host.team.added'));
      await this.load();
    } catch (error) {
      this.toast.error(error);
    } finally {
      this.busy.set(false);
    }
  }

  protected async remove(member: TeamMember): Promise<void> {
    const ok = await this.dialog.confirm({ title: this.i18n.t('host.team.removeConfirm', { name: member.fullName }), confirmText: this.i18n.t('common.remove'), danger: true });
    if (!ok) return;
    try {
      await this.api.delete(`api/host/team/${member.userId}`);
      this.members.update((list) => list.filter((m) => m.userId !== member.userId));
    } catch (error) {
      this.toast.error(error);
    }
  }

  private async load(): Promise<void> {
    try {
      this.members.set(await this.api.get<TeamMember[]>('api/host/team'));
    } catch (error) {
      this.toast.error(error);
    }
  }
}

import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '../core/i18n/translate.pipe';
import { EmptyState } from '../shared/ui';

@Component({
  selector: 'app-not-found',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink, EmptyState, TranslatePipe],
  template: `
    <div class="page narrow">
      <app-empty icon="search" [title]="'notFound.title' | t" [text]="'notFound.text' | t">
        <a routerLink="/" class="btn">{{ 'notFound.home' | t }}</a>
      </app-empty>
    </div>
  `,
})
export class NotFoundPage {}

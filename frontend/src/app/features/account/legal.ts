import { ChangeDetectionStrategy, Component, effect, inject, input, signal, untracked } from '@angular/core';
import { TranslatePipe } from '../../core/i18n/translate.pipe';
import { LegalKey, LegalService } from '../../core/legal.service';
import { LegalDocument } from '../../core/models';
import { Markdown } from '../../shared/markdown';
import { EmptyState, PageHead } from '../../shared/ui';

@Component({
  selector: 'app-legal',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Markdown, PageHead, EmptyState, TranslatePipe],
  template: `
    <div class="page narrow">
      <app-page-head [title]="(key() === 'privacidad' ? 'legal.privacy' : 'legal.terms') | t" back="/cuenta" />
      @if (doc(); as d) {
        <p class="tiny muted version">{{ 'legal.version' | t: { version: d.version, date: d.effectiveDate } }}</p>
        <app-markdown [source]="d.content" />
      } @else if (failed()) {
        <app-empty icon="alert" [title]="'errors.loadTitle' | t" />
      } @else {
        <div class="center-load"><span class="spinner"></span></div>
      }
    </div>
  `,
  styles: `.version { margin-bottom: 12px; }`,
})
export class LegalPage {
  private readonly legal = inject(LegalService);
  readonly key = input.required<string>();
  protected readonly doc = signal<LegalDocument | null>(null);
  protected readonly failed = signal(false);

  constructor() {
    effect(() => {
      const key: LegalKey = this.key() === 'privacidad' ? 'privacidad' : 'terminos';
      untracked(() => {
        this.doc.set(null);
        this.failed.set(false);
        this.legal
          .get(key)
          .then((doc) => this.doc.set(doc))
          .catch(() => this.failed.set(true));
      });
    });
  }
}

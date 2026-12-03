import { ChangeDetectionStrategy, Component, DestroyRef, inject, input, model, signal } from '@angular/core';
import { DOCUMENT_TYPES_ACCEPT, MAX_UPLOAD_BYTES, prepareUpload } from '../core/images';
import { TranslatePipe } from '../core/i18n/translate.pipe';
import { TranslateService } from '../core/i18n/translate.service';
import { ToastService } from '../core/toast.service';
import { Icon } from './icon';

/** Selector de una foto o PDF con vista previa. Reduce las fotos antes de subirlas. */
@Component({
  selector: 'app-file-picker',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Icon, TranslatePipe],
  template: `
    <label class="picker" [class.has]="!!file()">
      <input type="file" [accept]="accept()" (change)="pick($event)" class="sr-only" />
      @if (preview()) {
        <img [src]="preview()" alt="" />
      } @else if (file()) {
        <span class="doc"><app-icon name="file" [size]="28" /><span class="small ellipsis">{{ file()!.name }}</span></span>
      } @else {
        <span class="empty">
          @if (preparing()) {
            <span class="spinner"></span>
          } @else {
            <app-icon name="camera" [size]="28" />
          }
          <span class="small bold">{{ label() }}</span>
          <span class="tiny muted">{{ 'upload.hint' | t }}</span>
        </span>
      }
    </label>
    @if (file()) {
      <button type="button" class="link-btn small change" (click)="clear()">{{ 'upload.change' | t }}</button>
    }
  `,
  styles: `
    :host { display: block; }
    .picker { display: grid; place-items: center; aspect-ratio: 16 / 10; border: 2px dashed var(--border); border-radius: var(--radius); cursor: pointer; overflow: hidden; background: var(--surface-2); position: relative; }
    .picker.has { border-style: solid; }
    img { width: 100%; height: 100%; object-fit: cover; }
    .empty, .doc { display: flex; flex-direction: column; align-items: center; gap: 6px; color: var(--text-2); padding: 12px; text-align: center; max-width: 100%; }
    .change { margin-top: 6px; }
  `,
})
export class FilePicker {
  private readonly toast = inject(ToastService);
  private readonly i18n = inject(TranslateService);
  readonly label = input('');
  readonly accept = input(DOCUMENT_TYPES_ACCEPT);
  readonly file = model<File | null>(null);
  protected readonly preview = signal<string | null>(null);
  protected readonly preparing = signal(false);

  constructor() {
    inject(DestroyRef).onDestroy(() => this.revoke());
  }

  protected async pick(event: Event): Promise<void> {
    const inputEl = event.target as HTMLInputElement;
    const original = inputEl.files?.[0];
    inputEl.value = '';
    if (!original) {
      return;
    }

    this.preparing.set(true);
    try {
      const prepared = await prepareUpload(original);
      if (prepared.size > MAX_UPLOAD_BYTES) {
        this.toast.error(this.i18n.t('upload.tooLarge'));
        return;
      }

      this.revoke();
      this.preview.set(prepared.type.startsWith('image/') ? URL.createObjectURL(prepared) : null);
      this.file.set(prepared);
    } finally {
      this.preparing.set(false);
    }
  }

  protected clear(): void {
    this.revoke();
    this.file.set(null);
  }

  private revoke(): void {
    const url = this.preview();
    if (url) {
      URL.revokeObjectURL(url);
      this.preview.set(null);
    }
  }
}

import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  effect,
  inject,
  input,
  signal,
} from '@angular/core';
import { Capacitor } from '@capacitor/core';
import { Api, fileUrl, isPublicFile } from '../core/api';

/**
 * Muestra una imagen subida al servidor. Las fotos de vehículos son públicas;
 * las privadas (documentos, inspecciones) se descargan con la sesión del usuario.
 */
@Component({
  selector: 'app-file-image',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @if (src(); as url) {
      <img
        [src]="url"
        [alt]="alt()"
        [attr.loading]="lazy() ? 'lazy' : null"
        decoding="async"
        (error)="failed.set(true)"
        [class.hidden]="failed()"
      />
    }
    @if (!src() || failed()) {
      <div class="placeholder" aria-hidden="true">
        <svg
          viewBox="0 0 24 24"
          width="32"
          height="32"
          fill="none"
          stroke="currentColor"
          stroke-width="1.6"
          stroke-linecap="round"
          stroke-linejoin="round"
        >
          <path d="M5 17h14l-1.5-5.5a2 2 0 0 0-1.9-1.5H8.4a2 2 0 0 0-1.9 1.5Z" />
          <circle cx="7.5" cy="17.5" r="1.5" />
          <circle cx="16.5" cy="17.5" r="1.5" />
        </svg>
      </div>
    }
  `,
  styles: `
    :host {
      display: block;
      position: relative;
      overflow: hidden;
      background: var(--surface-2);
    }
    img {
      width: 100%;
      height: 100%;
      object-fit: cover;
      display: block;
    }
    .hidden {
      display: none;
    }
    .placeholder {
      position: absolute;
      inset: 0;
      display: grid;
      place-items: center;
      color: var(--text-3);
    }
  `,
})
export class FileImage {
  private readonly api = inject(Api);
  readonly key = input<string | null | undefined>(null);
  readonly alt = input('');
  readonly lazy = input(true);
  protected readonly src = signal<string | null>(null);
  protected readonly failed = signal(false);
  private objectUrl: string | null = null;

  constructor() {
    inject(DestroyRef).onDestroy(() => this.revoke());
    effect(() => {
      const key = this.key();
      this.failed.set(false);
      this.revoke();
      if (!key) {
        this.src.set(null);
        return;
      }

      if (isPublicFile(key)) {
        this.src.set(fileUrl(key));
        return;
      }

      this.src.set(null);
      this.api
        .blob(`api/files/${key}`)
        .then((blob) => {
          if (this.key() !== key) {
            return;
          }

          this.objectUrl = URL.createObjectURL(blob);
          this.src.set(this.objectUrl);
        })
        .catch(() => this.failed.set(true));
    });
  }

  private revoke(): void {
    if (this.objectUrl) {
      URL.revokeObjectURL(this.objectUrl);
      this.objectUrl = null;
    }
  }
}

/**
 * Abre un archivo privado (por ejemplo un PDF). En el navegador usa una pestaña nueva;
 * en el celular lo guarda en la caché y deja elegir la app para verlo.
 */
export async function openPrivateFile(api: Api, key: string): Promise<void> {
  if (isPublicFile(key)) {
    window.open(fileUrl(key) ?? '', '_blank', 'noopener');
    return;
  }

  const blob = await api.blob(`api/files/${key}`);
  if (Capacitor.isNativePlatform()) {
    await openOnDevice(blob);
    return;
  }

  const url = URL.createObjectURL(blob);
  window.open(url, '_blank', 'noopener');
  setTimeout(() => URL.revokeObjectURL(url), 60_000);
}

const EXTENSIONS: Record<string, string> = {
  'application/pdf': 'pdf',
  'image/jpeg': 'jpg',
  'image/png': 'png',
  'image/webp': 'webp',
};

async function openOnDevice(blob: Blob): Promise<void> {
  const [{ Filesystem, Directory }, { Share }] = await Promise.all([
    import('@capacitor/filesystem'),
    import('@capacitor/share'),
  ]);
  const data = await new Promise<string>((resolve, reject) => {
    const reader = new FileReader();
    reader.onload = () => resolve(String(reader.result).split(',')[1] ?? '');
    reader.onerror = () => reject(reader.error);
    reader.readAsDataURL(blob);
  });
  const path = `documento-${Date.now()}.${EXTENSIONS[blob.type] ?? 'bin'}`;
  const { uri } = await Filesystem.writeFile({ path, data, directory: Directory.Cache });
  await Share.share({ url: uri });
}

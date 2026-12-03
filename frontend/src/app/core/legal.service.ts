import { Injectable, inject } from '@angular/core';
import { Api } from './api';
import { LegalDocument } from './models';

export type LegalKey = 'terminos' | 'privacidad';

/** Términos y Política de Privacidad vigentes (con su versión). */
@Injectable({ providedIn: 'root' })
export class LegalService {
  private readonly api = inject(Api);
  private readonly cache = new Map<LegalKey, Promise<LegalDocument>>();

  get(key: LegalKey): Promise<LegalDocument> {
    let request = this.cache.get(key);
    if (!request) {
      request = this.api.get<LegalDocument>(`api/legal/${key}`);
      request.catch(() => this.cache.delete(key));
      this.cache.set(key, request);
    }

    return request;
  }

  async versions(): Promise<{ terms: LegalDocument; privacy: LegalDocument }> {
    const [terms, privacy] = await Promise.all([this.get('terminos'), this.get('privacidad')]);
    return { terms, privacy };
  }
}

import { DOCUMENT } from '@angular/common';
import { Injectable, inject } from '@angular/core';

interface BackEntry {
  run: () => void;
  /** Hojas y diálogos; también se cierran con la tecla Escape. */
  overlay: boolean;
}

/**
 * Acciones de "Atrás" en orden: lo último que se abrió se cierra primero.
 * Lo usan el botón Atrás de Android, la flecha del encabezado y la tecla Escape,
 * para cerrar una hoja o volver al paso anterior antes de salir de la pantalla.
 */
@Injectable({ providedIn: 'root' })
export class BackService {
  private readonly entries: BackEntry[] = [];

  constructor() {
    inject(DOCUMENT).addEventListener('keydown', (event: KeyboardEvent) => {
      if (event.key === 'Escape' && this.handle(true)) {
        event.preventDefault();
      }
    });
  }

  /** Registra una acción. Devuelve la función que la quita. */
  push(run: () => void, overlay = false): () => void {
    const entry: BackEntry = { run, overlay };
    this.entries.push(entry);
    return () => {
      const index = this.entries.indexOf(entry);
      if (index >= 0) {
        this.entries.splice(index, 1);
      }
    };
  }

  /** Ejecuta la última acción registrada. Devuelve false si no había ninguna. */
  handle(onlyOverlays = false): boolean {
    for (let i = this.entries.length - 1; i >= 0; i--) {
      const entry = this.entries[i];
      if (onlyOverlays && !entry.overlay) {
        continue;
      }

      entry.run();
      return true;
    }

    return false;
  }
}

import { Pipe, PipeTransform } from '@angular/core';
import { Opcion, etiqueta } from '../core/models';

/** 1250 → "RD$ 1,250.00" */
@Pipe({ name: 'rd' })
export class MonedaPipe implements PipeTransform {
  transform(n: number | null | undefined): string {
    return 'RD$ ' + (n ?? 0).toLocaleString('es-DO', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
  }
}

/** Muestra el texto en español de un valor de enumeración. */
@Pipe({ name: 'etq' })
export class EtiquetaPipe implements PipeTransform {
  transform<T>(v: T | null | undefined, lista: Opcion<T>[], vacio = '—'): string {
    return etiqueta(lista, v, vacio);
  }
}

/** "10:00:00" → "10:00" */
@Pipe({ name: 'hora' })
export class HoraPipe implements PipeTransform {
  transform(t: string | null | undefined): string {
    return (t ?? '').substring(0, 5);
  }
}

import { TestBed } from '@angular/core/testing';
import { TranslateService, lookup } from './translate.service';
import { ES } from './es';

describe('TranslateService', () => {
  let service: TranslateService;

  beforeEach(() => {
    service = TestBed.inject(TranslateService);
  });

  it('traduce y reemplaza parámetros', async () => {
    await service.setLang('es');
    expect(service.t('common.daysN', { count: 3 })).toBe('3 día(s)');
    await service.setLang('en');
    expect(service.t('common.daysN', { count: 3 })).toBe('3 day(s)');
    expect(service.locale()).toBe('en-US');
  });

  it('devuelve la clave si no existe', () => {
    expect(service.t('no.existe')).toBe('no.existe');
  });

  it('busca claves anidadas', () => {
    expect(lookup(ES, 'status.reservation.Pending')).toBe('Pendiente');
    expect(lookup(ES, 'status.reservation')).toBeUndefined();
  });
});

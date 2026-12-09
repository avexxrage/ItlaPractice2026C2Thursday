import { TestBed } from '@angular/core/testing';
import { RangeCalendar } from './range-calendar';

describe('RangeCalendar', () => {
  it('elige inicio y fin y no permite cruzar días ocupados', async () => {
    const fixture = TestBed.createComponent(RangeCalendar);
    fixture.componentRef.setInput('minDate', '2000-01-01');
    fixture.componentRef.setInput('busy', [
      { startDate: '2099-03-10T04:00:00Z', endDate: '2099-03-11T04:00:00Z' },
    ]);
    const calendar = fixture.componentInstance as unknown as {
      pick(date: string): void;
      start: () => string | null;
      end: () => string | null;
    };

    calendar.pick('2099-03-01');
    calendar.pick('2099-03-05');
    expect(calendar.start()).toBe('2099-03-01');
    expect(calendar.end()).toBe('2099-03-05');

    // Del 8 al 12 cruza el 10 (ocupado): se reinicia desde el 12.
    calendar.pick('2099-03-08');
    calendar.pick('2099-03-12');
    expect(calendar.start()).toBe('2099-03-12');
    expect(calendar.end()).toBeNull();
  });

  it('permite terminar o empezar en un día ocupado solo unas horas', () => {
    const fixture = TestBed.createComponent(RangeCalendar);
    fixture.componentRef.setInput('minDate', '2000-01-01');
    // Otra reserva termina el 20 a las 10:00 (hora de RD).
    fixture.componentRef.setInput('busy', [
      { startDate: '2099-03-18T14:00:00Z', endDate: '2099-03-20T14:00:00Z' },
    ]);
    const calendar = fixture.componentInstance as unknown as {
      pick(date: string): void;
      start: () => string | null;
      end: () => string | null;
    };

    calendar.pick('2099-03-20');
    calendar.pick('2099-03-23');
    expect(calendar.start()).toBe('2099-03-20');
    expect(calendar.end()).toBe('2099-03-23');

    calendar.pick('2099-03-14');
    calendar.pick('2099-03-18');
    expect(calendar.end()).toBe('2099-03-18');
  });
});

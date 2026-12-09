import { addDays, daysBetween, drToUtcIso, formatDate, formatMoney, utcToDrParts } from './format';

describe('fechas en hora de República Dominicana', () => {
  it('convierte la hora local de RD (UTC-4) a UTC', () => {
    expect(drToUtcIso('2026-12-05', '10:00')).toBe('2026-12-05T14:00:00.000Z');
    expect(drToUtcIso('2026-12-31', '21:30')).toBe('2027-01-01T01:30:00.000Z');
  });

  it('vuelve de UTC a fecha y hora de RD', () => {
    expect(utcToDrParts('2027-01-01T01:30:00.000Z')).toEqual({ date: '2026-12-31', time: '21:30' });
  });

  it('suma días y cuenta la diferencia entre fechas', () => {
    expect(addDays('2026-02-27', 2)).toBe('2026-03-01');
    expect(daysBetween('2026-12-01', '2026-12-08')).toBe(7);
  });

  it('muestra las fechas sin hora tal cual, sin cambio de zona', () => {
    expect(formatDate('2026-12-01', 'date', 'es-DO')).toContain('2026');
    expect(formatDate(null)).toBe('—');
    expect(formatDate('no es fecha')).toBe('—');
  });
});

describe('formatMoney', () => {
  it('muestra pesos dominicanos', () => {
    const text = formatMoney(3500, 'es-DO');
    expect(text).toContain('3');
    expect(text).toContain('500');
    expect(text).not.toContain('DOP');
  });

  it('se escribe igual en español e inglés', () => {
    expect(formatMoney(3500, 'en-US')).toBe(formatMoney(3500, 'es-DO'));
    expect(formatMoney(3500, 'es-DO').startsWith('RD$3')).toBe(true);
  });

  it('usa guion cuando no hay monto', () => {
    expect(formatMoney(null)).toBe('—');
  });
});

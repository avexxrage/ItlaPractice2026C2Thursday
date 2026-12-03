import { PASSWORD_RULE } from './register';
import { safeReturnUrl } from '../../core/guards';

describe('reglas de contraseña', () => {
  it('pide 8 caracteres con letras y números', () => {
    expect(PASSWORD_RULE.test('abc12345')).toBe(true);
    expect(PASSWORD_RULE.test('abcdefgh')).toBe(false);
    expect(PASSWORD_RULE.test('12345678')).toBe(false);
    expect(PASSWORD_RULE.test('ab1')).toBe(false);
  });
});

describe('safeReturnUrl', () => {
  it('solo acepta rutas internas', () => {
    expect(safeReturnUrl('/viajes/3')).toBe('/viajes/3');
    expect(safeReturnUrl('https://malicioso.com')).toBe('/');
    expect(safeReturnUrl('//malicioso.com')).toBe('/');
    expect(safeReturnUrl(undefined, '/admin')).toBe('/admin');
  });
});

import { renderMarkdown } from './markdown';

describe('renderMarkdown', () => {
  it('convierte títulos, listas y negritas', () => {
    const html = renderMarkdown('# Título\n\nTexto con **negrita**.\n\n- uno\n- dos');
    expect(html).toContain('<h2>Título</h2>');
    expect(html).toContain('<strong>negrita</strong>');
    expect(html).toContain('<ul><li>uno</li><li>dos</li></ul>');
  });

  it('escapa el HTML para evitar código malicioso', () => {
    const html = renderMarkdown('<script>alert(1)</script> <img src=x onerror=alert(1)>');
    expect(html).not.toContain('<script>');
    expect(html).not.toContain('<img');
    expect(html).toContain('&lt;script&gt;');
  });

  it('omite los comentarios de versión', () => {
    expect(renderMarkdown('<!-- version: 1.0 -->\nHola')).toBe('<p>Hola</p>');
  });
});

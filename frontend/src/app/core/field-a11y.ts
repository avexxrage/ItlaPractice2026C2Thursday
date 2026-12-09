/**
 * Conecta los mensajes de error de los formularios con su campo, para lectores de pantalla:
 * en cada `.field` con un `.error`, el campo queda con `aria-invalid` y `aria-describedby`.
 * Funciona en toda la app sin tocar cada formulario.
 */
export function linkFieldErrors(root: HTMLElement): () => void {
  let pending = false;
  let counter = 0;

  const update = () => {
    pending = false;
    for (const field of Array.from(root.querySelectorAll<HTMLElement>('.field'))) {
      const control = field.querySelector<HTMLElement>('input, select, textarea');
      if (!control) {
        continue;
      }

      const error = field.querySelector<HTMLElement>('.error');
      const describedBy = (control.getAttribute('aria-describedby') ?? '')
        .split(' ')
        .filter((id) => id && !id.startsWith('field-err-'));
      if (error) {
        error.id ||= `field-err-${++counter}`;
        describedBy.push(error.id);
        control.setAttribute('aria-invalid', 'true');
      } else {
        control.removeAttribute('aria-invalid');
      }

      if (describedBy.length) {
        control.setAttribute('aria-describedby', describedBy.join(' '));
      } else {
        control.removeAttribute('aria-describedby');
      }
    }
  };

  const observer = new MutationObserver(() => {
    if (!pending) {
      pending = true;
      requestAnimationFrame(update);
    }
  });
  observer.observe(root, { childList: true, subtree: true });
  update();
  return () => observer.disconnect();
}

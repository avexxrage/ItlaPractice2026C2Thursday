import { Directive, OnInit, computed, inject, signal } from '@angular/core';
import { AbstractControl, FormBuilder, FormGroup } from '@angular/forms';
import { ApiService, mensajeError } from '../core/api.service';
import { Entidad } from '../core/models';
import { ToastService } from '../core/toast.service';

const normalizar = (s: string) => s.normalize('NFD').replace(/[̀-ͯ]/g, '').toLowerCase();

/**
 * Lógica común de todas las páginas CRUD (listar, crear, editar y eliminar).
 * Cada página solo define su endpoint, su formulario y su plantilla; así se
 * aplica herencia en el frontend igual que GenericService en el backend.
 */
@Directive()
export abstract class CrudPage<T extends Entidad> implements OnInit {
  protected readonly api = inject(ApiService);
  protected readonly fb = inject(FormBuilder);
  protected readonly toast = inject(ToastService);

  /** Ruta del recurso en la API, por ejemplo "zonas". */
  abstract readonly endpoint: string;
  /** Nombre en singular para los mensajes ("zona", "estación"...). */
  abstract readonly nombre: string;
  abstract readonly form: FormGroup;
  /** Valores del formulario vacío. */
  protected abstract vacio(): Record<string, unknown>;

  readonly items = signal<T[]>([]);
  readonly cargando = signal(true);
  readonly guardando = signal(false);
  readonly editId = signal<number | null>(null);
  readonly error = signal('');
  readonly busqueda = signal('');

  readonly filtrados = computed(() => {
    const q = normalizar(this.busqueda().trim());
    const lista = this.items();
    return q ? lista.filter((i) => normalizar(this.textoBusqueda(i)).includes(q)) : lista;
  });

  ngOnInit(): void {
    this.load();
    this.cargarListas();
  }

  /** Carga las listas de apoyo para los <select> (clientes, estaciones...). */
  protected cargarListas(): void {}

  /** Texto en el que busca el buscador de la tabla. */
  protected textoBusqueda(item: T): string {
    return Object.values(item).filter((v) => typeof v === 'string' || typeof v === 'number').join(' ');
  }

  /** Cómo se llena el formulario al editar un registro. */
  protected aFormulario(item: T): Record<string, unknown> {
    return item as unknown as Record<string, unknown>;
  }

  /** Cómo se arma el cuerpo que se envía a la API. */
  protected aCuerpo(valores: Record<string, unknown>): Record<string, unknown> {
    const body = { ...valores };
    Object.keys(body).forEach((k) => { if (body[k] === '') body[k] = null; });
    return body;
  }

  /** Se ejecuta después de guardar o eliminar (para refrescar otras listas). */
  protected despuesDeGuardar(): void {}

  load(): void {
    this.cargando.set(true);
    this.api.getAll<T>(this.endpoint).subscribe({
      next: (d) => { this.items.set(d); this.cargando.set(false); },
      error: (e) => { this.cargando.set(false); this.error.set(mensajeError(e, 'cargar la lista')); },
    });
  }

  submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      this.error.set('Hay campos por completar o corregir.');
      return;
    }
    const id = this.editId();
    const body = this.aCuerpo(this.form.getRawValue());
    const req = id ? this.api.update<T>(this.endpoint, id, body) : this.api.create<T>(this.endpoint, body);
    this.guardando.set(true);
    this.error.set('');
    req.subscribe({
      next: () => {
        this.guardando.set(false);
        this.toast.ok(id ? `Cambios guardados en ${this.nombre}.` : `${this.capital(this.nombre)} creada correctamente.`.replace('creada', this.genero()));
        this.resetForm();
        this.load();
        this.despuesDeGuardar();
      },
      error: (e) => { this.guardando.set(false); this.error.set(mensajeError(e, 'guardar')); },
    });
  }

  edit(item: T): void {
    this.editId.set(item.id);
    this.error.set('');
    this.form.reset(this.vacio());
    this.form.patchValue(this.aFormulario(item));
    document.getElementById('formulario')?.scrollIntoView({ behavior: 'smooth', block: 'start' });
  }

  remove(item: T, descripcion: string): void {
    if (!confirm(`¿Eliminar ${this.nombre} "${descripcion}"? Esta acción no se puede deshacer.`)) return;
    this.api.delete(this.endpoint, item.id).subscribe({
      next: () => {
        this.toast.ok(`${this.capital(this.nombre)} eliminada.`.replace('eliminada', this.genero('eliminada')));
        if (this.editId() === item.id) this.resetForm();
        this.load();
        this.despuesDeGuardar();
      },
      error: (e) => this.toast.error(mensajeError(e, 'eliminar')),
    });
  }

  resetForm(): void {
    this.editId.set(null);
    this.error.set('');
    this.form.reset(this.vacio());
  }

  /** Mensaje de validación de un campo, o '' si está bien. */
  err(campo: string): string {
    const c: AbstractControl | null = this.form.get(campo);
    if (!c || !c.invalid || !(c.touched || c.dirty)) return '';
    const e = c.errors ?? {};
    if (e['required']) return 'Este campo es obligatorio.';
    if (e['min']) return `El valor mínimo es ${e['min'].min}.`;
    if (e['max']) return `El valor máximo es ${e['max'].max}.`;
    if (e['maxlength']) return `Máximo ${e['maxlength'].requiredLength} caracteres.`;
    if (e['email']) return 'Escribe un correo válido.';
    if (e['pattern']) return 'El formato no es válido.';
    return 'Valor no válido.';
  }

  /** Palabras femeninas/masculinas para los mensajes: "Zona creada", "Juego creado". */
  protected masculino = false;
  private genero(palabra = 'creada') { return this.masculino ? palabra.replace(/a$/, 'o') : palabra; }
  private capital(s: string) { return s.charAt(0).toUpperCase() + s.slice(1); }
}

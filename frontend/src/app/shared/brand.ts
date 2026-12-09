import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { environment } from '../../environments/environment';

/**
 * Logo de la marca: llave con el sol del Caribe en el aro, y el nombre con el
 * punto de la "i" convertido en el mismo sol.
 */
@Component({
  selector: 'app-brand',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { '[attr.aria-label]': 'name', role: 'img', '[class.inverse]': 'inverse()' },
  template: `
    @if (mark()) {
      <svg class="mark" viewBox="0 0 64 64" aria-hidden="true" focusable="false">
        <rect width="64" height="64" rx="15" class="tile" />
        <g transform="translate(1.5 0.5) rotate(-38 32 32)">
          <circle cx="20" cy="32" r="11" fill="none" stroke="#fff" stroke-width="6.5" />
          <circle cx="20" cy="32" r="4.2" class="sun" />
          <path
            d="M30 28.8 H54.5 a3.2 3.2 0 0 1 0 6.4 H52 v4.6 a2.6 2.6 0 0 1 -5.2 0 v-4.6 H44 v2.8 a2.6 2.6 0 0 1 -5.2 0 v-2.8 H30 Z"
            fill="#fff"
          />
        </g>
      </svg>
    }
    @if (word()) {
      <span class="word" aria-hidden="true"
        >Car<span class="i">ı<span class="dot"></span></span>Keys</span
      >
    }
  `,
  styles: `
    :host {
      display: inline-flex;
      align-items: center;
      gap: 0.32em;
      font-family: var(--font-brand);
      font-weight: 800;
      letter-spacing: -0.02em;
      line-height: 1;
      color: var(--text);
      white-space: nowrap;
    }
    :host(.inverse) {
      color: #fff;
    }
    .mark {
      width: 1.3em;
      height: 1.3em;
      flex-shrink: 0;
    }
    .tile {
      fill: #0b7a5e;
    }
    .sun,
    .dot {
      fill: #ff6a3d;
      background: #ff6a3d;
    }
    .i {
      position: relative;
      display: inline-block;
    }
    .dot {
      position: absolute;
      left: 50%;
      top: 0.035em;
      width: 0.22em;
      height: 0.22em;
      border-radius: 50%;
      transform: translateX(-50%);
    }
  `,
})
export class Brand {
  /** Muestra el ícono junto al nombre. */
  readonly mark = input(true);
  /** Muestra el nombre junto al ícono. */
  readonly word = input(true);
  /** Texto blanco, para fondos de color. */
  readonly inverse = input(false);
  protected readonly name = environment.appName;
}

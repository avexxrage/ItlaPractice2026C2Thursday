import { Location } from '@angular/common';
import { Router } from '@angular/router';
import { App } from '@capacitor/app';
import { Capacitor } from '@capacitor/core';
import { SplashScreen } from '@capacitor/splash-screen';
import { StatusBar, Style } from '@capacitor/status-bar';
import { BackService } from './back.service';

/** Ajustes propios del celular (barra de estado, pantalla de inicio y botón Atrás de Android). */
export async function setupNative(
  router: Router,
  location: Location,
  backs: BackService,
  onResume: () => void,
): Promise<void> {
  if (!Capacitor.isNativePlatform()) {
    return;
  }

  try {
    const dark = window.matchMedia?.('(prefers-color-scheme: dark)').matches ?? false;
    await StatusBar.setStyle({ style: dark ? Style.Dark : Style.Light });
    if (Capacitor.getPlatform() === 'android') {
      await StatusBar.setBackgroundColor({ color: dark ? '#0f1412' : '#ffffff' });
    }
  } catch {
    // La barra de estado es solo estética.
  }

  await App.addListener('backButton', ({ canGoBack }) => {
    // Primero cierra la hoja o el diálogo abierto, o vuelve al paso anterior.
    if (backs.handle()) {
      return;
    }

    const atRoot = router.url === '/' || router.url.startsWith('/?');
    if (atRoot) {
      void App.exitApp();
    } else if (canGoBack) {
      location.back();
    } else {
      // Abierta desde un enlace: Atrás lleva al inicio en vez de cerrar la app.
      void router.navigateByUrl('/');
    }
  });

  // Al volver a la app: recupera la sesión si abrió sin conexión y actualiza los avisos.
  await App.addListener('resume', () => onResume());

  // Enlaces que abren la app (por ejemplo, desde un correo).
  await App.addListener('appUrlOpen', ({ url }) => {
    try {
      const parsed = new URL(url);
      const path = parsed.pathname + parsed.search;
      if (path.startsWith('/')) {
        void router.navigateByUrl(path);
      }
    } catch {
      // Enlace no válido: se ignora.
    }
  });

  await SplashScreen.hide();
}

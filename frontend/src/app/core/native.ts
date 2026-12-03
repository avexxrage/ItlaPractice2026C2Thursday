import { Location } from '@angular/common';
import { Router } from '@angular/router';
import { App } from '@capacitor/app';
import { Capacitor } from '@capacitor/core';
import { SplashScreen } from '@capacitor/splash-screen';
import { StatusBar, Style } from '@capacitor/status-bar';

/** Ajustes propios del celular (barra de estado, pantalla de inicio y botón Atrás de Android). */
export async function setupNative(router: Router, location: Location): Promise<void> {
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
    const atRoot = router.url === '/' || router.url.startsWith('/?');
    if (canGoBack && !atRoot) {
      location.back();
    } else {
      void App.exitApp();
    }
  });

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

import type { CapacitorConfig } from '@capacitor/cli';

// El identificador (appId) no se puede cambiar después de publicar en Google Play.
const config: CapacitorConfig = {
  appId: 'com.rueda.alquiler',
  appName: 'Rueda',
  webDir: 'dist/frontend/browser',
  android: {
    allowMixedContent: false,
  },
  plugins: {
    SplashScreen: {
      launchShowDuration: 1500,
      launchAutoHide: false,
      backgroundColor: '#0b7a5e',
      showSpinner: false,
    },
    Keyboard: {
      resize: 'body',
    },
  },
};

export default config;

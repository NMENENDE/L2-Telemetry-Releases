# L2 Telemetry Pro

Canal gratuito de distribución para Windows x64. Las versiones estables incluyen el instalador NSIS, su blockmap y latest.yml para electron-updater.

La compilación pública no incluye sesiones, configuración del jugador ni capturas. Los datos locales se guardan en %APPDATA%/L2 Telemetry Pro/captura.

## Compilación

En Windows: npm install; powershell -File build/build-native.ps1; node tests/test-updater.cjs; node tests/test-activity.cjs; npx electron-builder --win nsis --x64 --publish never.

La distribución no utiliza certificados comerciales de firma. Windows puede solicitar confirmación al ejecutar un instalador sin firma. No se modifica la configuración de seguridad.

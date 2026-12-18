# L2 Telemetry Pro

Aplicación de Windows x64 que integra el dashboard, Windows OCR y el motor de captura visual de LU4 en un único ejecutable. La interfaz usa Microsoft Edge WebView2, sin otra aplicación de telemetría ni un proceso OCR PowerShell.

El instalador gratuito se publica en Releases y la aplicación busca actualizaciones al iniciar. Conserva los datos locales en `%APPDATA%\L2 Telemetry Pro\captura`. Requiere Windows con OCR instalado, .NET Framework 4.8 y WebView2 Runtime.

La captura lee las regiones visibles de LU4 cuando está en primer plano. No modifica el juego ni automatiza acciones. Las capturas pendientes se procesan en orden; los bloques sin continuidad segura quedan registrados para revisión. El historial completo tiene checkpoints periódicos y un registro incremental entre ellos.

Para compilar en Windows: `./build/build-unified.ps1`; para verificar el motor: `./build/test-unified.ps1`. El SDK WebView2 se descarga desde NuGet con versión y checksum fijados. `npm install` y `npx electron-builder --prepackaged desktop --win nsis --x64 --publish never` generan el instalador NSIS; electron-builder se usa únicamente como herramienta de empaquetado.

Los archivos de distribución no incluyen sesiones, configuración, capturas ni datos de jugadores.

Captura real integrada al launcher medieval. Actualizaciones al iniciar; skills y Combat Pulse; lectura de party independiente de la cola AOE. Historial fuera de la carpeta de instalación. Lecturas OCR provisionales: validación de party y AOE en vivo pendiente.

0.15.7 corrige los archivos binarios de OCR incompletos del primer paquete. La compilación verifica tamaños y SHA256 del runtime antes de generar el instalador.

0.15.8 conserva también el acceso directo de Belegost apuntando a la instalación con actualizaciones automáticas.

0.15.9: Reanudar vuelve a iniciar el motor si se cerró. Reconexión limitada ante salidas inesperadas, aviso de estado real y registro de diagnóstico del motor.

0.15.10: Combat Pulse confirma y conserva DEAD con evidencia del propio personaje, limpia el estado al revivir y lee CP/HP/MP por separado de la cola del chat AOE. Corrección del recorte numérico del HUD.

0.15.11 conserva la evidencia de vida/muerte más reciente en la sesión: recuperar HP reemplaza una muerte anterior, incluso al pausar o restaurar el panel.

0.15.12 corrige la geometría de las ocho filas de party: nombres completos sin recortar el margen de captura, acuerdo de dos umbrales OCR y confirmación entre capturas.

0.15.13 agrega una señal visual breve de combate cuando la cola AOE atrasa los totales. Solo responde a líneas nuevas de daño del propio personaje; no suma eventos ni cantidades a la sesión. El indicador distingue esta señal de la lectura cronológica.

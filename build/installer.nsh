!macro customInit
  ; Preserve the locally deployed 0.15.5 data before NSIS replaces its directory.
  IfFileExists "$APPDATA\L2 Telemetry Pro\captura\configuracion.json" migration_done
  IfFileExists "$LOCALAPPDATA\Programs\L2 Telemetry Pro\datos-live\configuracion.json" 0 migration_done
  CreateDirectory "$APPDATA\L2 Telemetry Pro\captura"
  ClearErrors
  CopyFiles /SILENT "$LOCALAPPDATA\Programs\L2 Telemetry Pro\datos-live\*.*" "$APPDATA\L2 Telemetry Pro\captura"
  IfErrors migration_failed migration_done
migration_failed:
  MessageBox MB_OK|MB_ICONSTOP "No se pudieron conservar los datos de captura. La instalación se detendrá."
  Abort
migration_done:
!macroend

!macro customInstall
  CreateShortCut "$DESKTOP\L2 Telemetry Pro — Belegost.lnk" "$INSTDIR\L2 Telemetry Pro.exe" "" "$INSTDIR\L2 Telemetry Pro.exe" 0
!macroend

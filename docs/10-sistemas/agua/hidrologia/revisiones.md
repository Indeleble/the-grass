# Revisiones — Hidrología

## Cambios sin revisión — 2026-11-23 (antes de la primera revisión)
Por la primera revisión de `mundo/generacion-del-mapa` (ver su `revisiones.md`, decisión D7), con aprobación del usuario:
- Regla 11: el agua sale del mapa solo por los puntos de salida del río (las celdas del borde aguas abajo que ocupa el cauce), no por todo el borde; generación drena el terreno hacia el cauce.
- Interacción, Dependencias y Referencias cruzadas: generación entrega la columna de estratos, el mapa estático del agua (con puntos de entrada y salida) y el punto de inicio.
Huellas (git hash-object, tras los cambios):
- docs/10-sistemas/agua/hidrologia/especificacion.md: bd3be21b661c3985dd6763723d5d6e59e8f28d55
- docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md: f023d46b9dd90e2daf974d5d2aa1a94ba7e0ddfb

# Historia 004: El suelo sin excavar (altura, color y hierba)

> **Épica**: suavizado-del-terreno (`production/epics/suavizado-del-terreno.md`) · **MVP**: sí
> **Estado**: Lista
> **Capa**: Presentación · **Tipo**: Lógica · **Estimación**: M
> **Especificación**: `mundo/terraformacion` (aprobada), «Forma de lo excavado» · **ADR**: ADR-0017 (aprobado; nota del 2026-12-28)
> **Spike**: `prototypes/spike-suavizado-terrain3d/INFORME.md`, fila 4.

## Criterios de aceptación
- [ ] Para las casillas excavadas que cubre una forma se calcula el suelo «como si no hubiera zanja» (altura, color y hierba), rellenado desde los lados. Test antes.
- [ ] Las casillas sin forma (zanjas de partidas viejas, rellenos, caminos) quedan como hoy.
- [ ] **En pantalla no cambia nada todavía**: lo calculado queda disponible y no se sube a Terrain3D hasta la 006, que es la que talla la zanja. Si no, las zanjas desaparecerían.
- [ ] Sin cambios no recalcula ni reserva.

## Archivos (hasta 4)
Uno nuevo en `Presentation/View`, `ValleyTerrainFeed`, `TerrainUploadPump`, `GreeneryFeed`; los tres últimos solo si no activan el cambio visible.

## Dependencias
003.

## Definición de hecho (copiada de CLAUDE.md)
- Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.

# Historia 049: La vista no usa las herramientas ni la cámara

> **Épica**: calidad-de-codigo (`production/epics/calidad-de-codigo.md`)
> **Arreglo de**: auditoria-calidad-2027-01-01 (Q-A4, Presentation)
> **Estado**: Bloqueada (002)
> **Capa**: Presentación
> **Tipo**: Lógica (refactor puro)
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
**Origen**: en `src/Presentation`, `Tools` y `Camera` usan `View`, y `View` los usa a ellos en dos sitios: `ValleyTerrainFeed.cs` (por `BuiltWalls`) y `WaterCeilingMirror.cs` (por `IWaterSurfaceView`).
**Qué hace**: `BuiltWalls` y el contrato `IWaterSurfaceView` pasan a `View`.
**Especificación**: N/A (sin comportamiento nuevo) · **ADR**: ADR-0011 (aprobado) · **Ensamblado**: Presentation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] CA-H049-1: `View` no usa `Tools` ni `Camera`; los cruces se borran de `folder-cycles-baseline.txt`.
- [ ] CA-H049-2: `BuiltWalls` no necesita nada de `Tools` en su carpeta nueva. Si lo necesita, ese trozo se queda en `Tools` y se dice.
- [ ] CA-H049-3: sin cambio de comportamiento: `Presentation.Tests` en verde antes y después, sin tocar aserciones (solo `using`).
- [ ] CA-H049-4: commits solo `refactor(...)`, con `git mv`.

## Archivos
Contados sobre el código (2027-01-01), 5 de producción:
- src/Presentation/View/BuiltWalls.cs (viene de `Tools/`)
- src/Presentation/View/IWaterSurfaceView.cs (viene de `Camera/`)
- src/Presentation/View/ValleyTerrainFeed.cs
- src/Presentation/View/WaterCeilingMirror.cs
- src/Game/Valley/CameraController.cs (solo si le falta el `using`)

## Fuera de alcance
Ordenar `Tools` por dentro.

## Dependencias
Depende de: 002.

## Evidencias
**Exigido**: los tests existentes en verde y la línea base más corta.
**Fallo inicial**: N/A (refactor puro, sin comportamiento nuevo)
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Refactor: sin test nuevo.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

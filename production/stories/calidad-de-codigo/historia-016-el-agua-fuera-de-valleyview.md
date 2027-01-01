# Historia 016: El agua sale de ValleyView

> **Épica**: calidad-de-codigo (`production/epics/calidad-de-codigo.md`)
> **Arreglo de**: auditoria-calidad-2027-01-01 (Q-H3)
> **Estado**: En curso
> **Capa**: Presentación
> **Tipo**: UI (refactor)
> **Estimación**: S
> **Rama**: sesion/r1354-calidad-015
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
**Origen**: `ValleyView` guarda la conexión del agua en un `Action?` (`_attachWater`) que además hace de indicador de si falta hacerla.
**Qué hace**: `ValleyWater` monta la lámina, comparte con ella lo excavado y las acequias, y lleva el techo de agua de la cámara (`WaterCeilingMirror`).
**Especificación**: N/A (sin comportamiento nuevo) · **ADR**: ADR-0010, ADR-0011 y ADR-0017 (aprobados) · **Ensamblado**: Game · **APIs de Godot**: las que ya usa

## Criterios de aceptación
- [ ] CA-H016-1: `ValleyView` no guarda `_attachWater` ni tiene `ShowTheWater`; el estado «falta conectar» tiene nombre en `ValleyWater`.
- [ ] CA-H016-2: la lámina sigue conectándose en el mismo momento que hoy y una sola vez.
- [ ] CA-H016-3: ninguna regla nueva en Game (medida 5).
- [ ] CA-H016-4: sin cambio de comportamiento: batería rápida en verde sin tocar tests; dos capturas del mismo sitio, antes y después, con río, una acequia seca a su lado y una excavación, sin diferencias a la vista.

## Archivos
Contados sobre el código (2027-01-01), 2 de producción:
- src/Game/Valley/ValleyWater.cs (nuevo)
- src/Game/Valley/ValleyView.cs

## Fuera de alcance
`WaterSurfaceView` y sus sombreadores.

## Dependencias
Depende de: 015 (mismo archivo).

## Evidencias
**Exigido**: los tests existentes en verde y las dos capturas.
**Fallo inicial**: el movimiento es un refactor, pero la decisión «una sola vez, cuando el suelo está montado» (CA-H016-2) pasa a `Presentation` (`OnceOnBuiltGround`) con test. `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~OnceOnBuiltGroundTests" -m:1`:
`ItIsDoneOnTheFirstFrameWithTheGroundAndNeverAgain [FAIL] Assert.Equal() Failure: Expected: 1, Actual: 0`; `OneThatFailsIsStillAwaiting [FAIL] Assert.Throws() Failure: No exception was thrown` (2 fallan, 1 pasa: la de esperar ya se cumple con la firma vacía).
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Refactor: sin test nuevo.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (No cambia; capturas de CA-H016-4.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

# Historia 016: El agua sale de ValleyView

> **Épica**: calidad-de-codigo (`production/epics/calidad-de-codigo.md`)
> **Arreglo de**: auditoria-calidad-2027-01-01 (Q-H3)
> **Estado**: Hecha (2027-01-02)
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
- [x] CA-H016-1: `ValleyView` no guarda `_attachWater` ni tiene `ShowTheWater`; el estado «falta conectar» tiene nombre en `ValleyWater`. (`_sheetToConnect`.)
- [x] CA-H016-2: la lámina sigue conectándose en el mismo momento que hoy y una sola vez. (`OnceOnBuiltGroundTests`; el momento, por el diff.)
- [x] CA-H016-3: ninguna regla nueva en Game (medida 5).
- [ ] CA-H016-4: sin cambio de comportamiento: batería rápida en verde sin tocar tests; dos capturas del mismo sitio, antes y después, con río, una acequia seca a su lado y una excavación, sin diferencias a la vista. (Batería hecha; faltan las capturas.)

## Archivos
3 de producción:
- src/Game/Valley/ValleyWater.cs (nuevo)
- src/Game/Valley/ValleyView.cs
- src/Presentation/Valley/OnceOnBuiltGround.cs (nuevo)
- tests/Presentation.Tests/Valley/OnceOnBuiltGroundTests.cs (nuevo)

## Fuera de alcance
`WaterSurfaceView` y sus sombreadores.

## Dependencias
Depende de: 015 (mismo archivo).

## Evidencias
**Exigido**: los tests existentes en verde y las dos capturas.
**Fallo inicial**: el movimiento es un refactor, pero la decisión «una sola vez, cuando el suelo está montado» (CA-H016-2) pasa a `Presentation` (`OnceOnBuiltGround`) con test. `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~OnceOnBuiltGroundTests" -m:1`:
`ItIsDoneOnTheFirstFrameWithTheGroundAndNeverAgain [FAIL] Assert.Equal() Failure: Expected: 1, Actual: 0`; `OneThatFailsIsStillAwaiting [FAIL] Assert.Throws() Failure: No exception was thrown` (2 fallan, 1 pasa: la de esperar ya se cumple con la firma vacía).
**Verde final**: `dotnet build TheGrass.sln` sin avisos, `dotnet format --verify-no-changes` limpio, `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: Presentation 4226 pasan; Simulation 12478 pasan, 1 omitido; 0 fallan (cubre también la 015).
**Capturas (las toma la principal)**: mismo sitio antes (`main`) y después, con río, una acequia seca junto a él y una excavación. Mirar: la lámina aparece al cargar, con el mismo color y orilla; no se ve río dentro de la acequia seca ni a través de la excavación; el agua de las acequias igual que antes; la cámara no se mete bajo el agua al acercarla al río.

## Revisión de código
Autorrevisión de la sesión (2027-01-01), commits `20ac6252f..0851ac6a2`; la independiente queda pendiente, antes de integrar.
- Sin defectos vistos. La lámina se conecta en el mismo punto del fotograma (tras las publicaciones, antes de muros y pasarelas), se pide la textura cada fotograma y, si conectar falla, se reintenta, como antes.
- El nodo `Water` se busca ahora al montar el valle y no en `_Ready`; solo se usaba desde entonces.
- `[PREGUNTA: aplicada la recomendada: la espera de «una sola vez» sale a Presentation, un archivo más que los dos previstos]`

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Refactor: sin test nuevo.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (No cambia; capturas de CA-H016-4.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2027-01-02 (cierre en lote) · **Evidencias**: 2027-01-02-bateria-b.md (commit 31b8430a8), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Aceptado por el usuario (2027-01-02): tareas internas, no visibles

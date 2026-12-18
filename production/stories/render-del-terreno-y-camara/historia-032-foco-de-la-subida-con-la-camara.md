# Historia 032: Foco de la subida con la cámara

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Lista (4 archivos de producción, contados contra `main` en `ba1dad43` el 2026-12-18; sin ADR por aprobar). Va antes de la [020](historia-020-faldon-niebla-y-capturas.md). Abierta por la revisión independiente de render (r295, hallazgo 6)
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: historia/render-del-terreno-y-camara-032-foco-de-la-subida-con-la-camara
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-18

## Contexto
`ValleyView.Start` fija el `UploadFocus` una sola vez (`ValleyView.cs:81`): la caja visible es todo el mapa y el pivote el centro, y `_process` lo pasa tal cual cada fotograma (`ValleyView.cs:57`). La cámara nunca lo actualiza. La prioridad «en vista y cerca del pivote» de la [031](historia-031-subida-con-miles-de-trozos-sucios.md) (`Rank(InView, DistanceSquared, Index)` de `UploadScheduler`) y la selección de los 32 mejores no hacen nada útil en el valle: todos los trozos están «en vista» y a la misma distancia del centro. No es un defecto visible hoy, pero la [020](historia-020-faldon-niebla-y-capturas.md) y las obras grandes (terraformar, caminos) asumen un foco vivo.

**Especificación**: `docs/10-sistemas/interfaz/camara-y-controles/especificacion.md` (estado: aprobado), requisitos visuales
**Requisitos**: TR-render-001, TR-render-002
**ADR**: ADR-0017 (estado: aprobado), D3 y D6
**Resumen del ADR**: la subida prioriza lo que se ve y lo cercano al pivote; la cámara lee del terreno, nunca lo escribe.
**Versión del ADR**: ADR-0017 2026-12-07 (nota posterior 2026-12-16)
**Ensamblado**: Presentation (la caja visible) y Game (el cableado)
**APIs de Godot**: Ninguna nueva
**Reglas del manifiesto (esta capa)**:
- Obligatorio: no se reserva memoria por fotograma (`.claude/rules/game.md`); el orden de subida sigue siendo el de la 031.
- Prohibido: reglas en `Game`; la caja visible se calcula en `Presentation`, no en el nodo.
- Límite: subidas ≤ 2 ms de CPU por fotograma (p99).

## Criterios de aceptación
- [ ] CA-H032-1: `CameraProjection` da la **caja visible sobre el suelo** (`WorldPoint` mínimo y máximo, en metros, recortada al mapa) a partir de los cuatro rayos de las esquinas de la vista. Un rayo que no toca el suelo (horizonte) usa su punto a la distancia de recorte lejano. Tests en `Presentation.Tests` escritos antes: (a) cámara cenital sobre el centro con campo de visión y altura conocidos: caja centrada de lado calculable (error < 0,01 m); (b) cámara inclinada con horizonte: la caja se recorta al mapa; (c) cámara en una esquina: caja recortada al mapa, nunca con mínimo > máximo.
- [ ] CA-H032-2: cada fotograma el `UploadFocus` que recibe `ValleyTerrainFeed.Frame` sale de la cámara: pivote = el de la cámara, caja = la de CA-H032-1. Test en `Presentation.Tests` con un doble: tras mover el pivote, el primer lote de `NextBatch` trae antes los trozos de la caja y más cercanos al pivote nuevo (mismo orden total de la 031).
- [ ] CA-H032-3: 0 B por fotograma por esta vía (`GC.GetAllocatedBytesForCurrentThread()` alrededor del cálculo de la caja, 600 fotogramas de un test; `UploadFocus` y `WorldPoint` son valores).
- [ ] CA-H032-4: en el valle, tras `Build`, se ensucian 64 trozos fuera de la vista y 64 dentro: se suben primero los de dentro (registro con el orden de los 32 primeros trozos subidos y la posición de la cámara; sin captura por ser orden de subida).
- [ ] CA-H032-5: tests existentes de `UploadScheduler` y `CameraProjection` siguen en verde; `tools/comprobar-premisas.ps1` sin hallazgos.

## Notas de implementación
- `CameraController.Projection` ya da la proyección efectiva de la cámara; el pivote se lee del `CameraRig`. La caja vive en `CameraProjection` (o un método estático junto a él) para testear sin motor.
- Orden de ejecución: `CameraNode._Process` y `ValleyView._Process` no tienen orden garantizado; el foco puede ir un fotograma por detrás de la cámara y no importa (la prioridad es un orden de subida, no una condición). Se anota en el código con una frase, no se fuerza con prioridades de nodo.
- El método de la caja puede ser el mismo que pida la [020](historia-020-faldon-niebla-y-capturas.md) para el faldón: si ya existe, se reutiliza.
- `[PREGUNTA: aplicada la recomendada: la caja visible se recorta al mapa y usa el recorte lejano para los rayos al horizonte, en vez de limitarla por una distancia de datos nueva]`

## Fuera de alcance
- Cambios al planificador y a su orden (031); la niebla, el faldón y el recorte vertical.

## Archivos
- src/Presentation/Camera/CameraProjection.cs (la caja visible)
- src/Game/Valley/CameraController.cs (expone el foco)
- src/Game/Valley/CameraNode.cs o `ValleyView.cs`: uno de los dos cablea el foco; se elige el que deje menos lógica en el nodo (recomendado `ValleyView.cs`, que ya posee `_focus`)
- src/Game/Valley/ValleyView.cs (de 019a)

4 de producción como máximo (3 si el cableado cabe en `ValleyView.cs` y `CameraController.cs`), contados contra `main` el 2026-12-18. Tests, que no cuentan: `tests/Presentation.Tests/Camera/CameraProjectionTests.cs`, `tests/Presentation.Tests/Valley/CameraControllerTests.cs`.
**Hash**: `b8dd4e089ab7259d`, sin cambio (no toca la simulación; sin soak).

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit antes que la implementación.
**Fallo inicial** (esperado, lo rellena /dev-story): con la firma de la caja visible ya compilando y devolviendo la caja vacía, `CameraProjectionTests.GroundBox_TopDownCameraOverTheCentre_...` falla con la aserción «caja mínima (0, 0) ≠ (x₀, z₀) calculada» (CA-H032-1a), y el test del foco falla con «el primer lote trae el trozo del extremo opuesto» (CA-H032-2). «No compila» no cuenta.
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: [019b-3](historia-019b-3-camara-en-pantalla.md) (cámara en pantalla, Hecha) y [031](historia-031-subida-con-miles-de-trozos-sucios.md) (el orden que usa el foco).
- Comparte `ValleyView.cs` con 019c, 020, 023b, 023c, 026, 028b-2, 036 y herramientas 017a: en serie.
- Desbloquea: [020](historia-020-faldon-niebla-y-capturas.md).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: orden de subida)
- [ ] /revisar-codigo aprobado.

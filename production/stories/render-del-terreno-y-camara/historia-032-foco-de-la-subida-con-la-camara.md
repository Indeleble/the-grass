# Historia 032: Foco de la subida con la cámara

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Hecha (2026-12-19)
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
**Fallo inicial** (commit `aa8b3397`, con `VisibleGround` y `UploadFocus` ya compilando y devolviendo una caja degenerada): `CameraProjectionTests.VisibleGround_TopDownOverTheCentre_IsACentredBoxOfKnownSide` falla con `Expected: 1917,10…, Actual: 2000` (caja mínima); `VisibleGround_WithTheHorizonInView_IsClippedToTheMap` con `Expected: 0, Actual: 2099,6`; `VisibleGround_FromACorner_…` con valor fuera del mapa (`-259,8`); `CameraControllerTests.UploadFocus_AfterMovingThePivot_…` con `Expected: WorldPoint { X = 500, Z = 500 }, Actual: { X = 0, Z = 0 }`; `UploadFocus_FedToTheScheduler_…` con `Expected: [13734, 1260], Actual: [1260, 13734]` (sube antes el trozo del origen que el del pivote).
**Verde final**: rápidas `dotnet test TheGrass.sln --filter "Category!=Slow"`: 1721 (Presentation) y 8593 (Simulation) correctas, 0 con error, build sin warnings; `comprobar-premisas.ps1` sin hallazgos. Feat `ce06d564`.
**Desviaciones anotadas**:
- CA-H032-4 (orden en el valle con 64 + 64 trozos) no se ejecuta en el motor: esta sesión no abre Godot. Lo cubre `UploadFocus_FedToTheScheduler_UploadsFirstWhatIsInViewNearTheNewPivot` (mismo planificador y el foco real del controlador). Queda para la primera captura/sonda del valle (`--valley-probe`).
- La caja se calcula sobre el plano a la altura del pivote, no sobre el relieve real (suficiente para ordenar la subida; la 020 puede afinarla si la necesita para el faldón).
- `ValleyView.Start` sigue fijando el foco de pantalla completa solo para el escenario de la sonda (`ProbeSetupOf`); en marcha el foco es el vivo de la cámara, así que la sonda mide ahora el escenario con el foco real.
- Cableado en `ValleyView.cs` (4 archivos de producción: `CameraProjection`, `CameraController`, `CameraNode` para exponer el foco y `ValleyView`).

## Revisión de código
Autorrevisión según `/revisar-codigo` (una pasada, misma sesión): la caja se calcula en `Presentation` (`CameraProjection.VisibleGround`, solo valores, sin reservas: test de 600 llamadas a 0 B), el controlador la guarda con la instantánea del `Tick` (sin lógica de cámara en los nodos), `CameraNode` solo expone el foco y `ValleyView` lo copia cada fotograma, con una frase sobre el desfase de un fotograma. Sin números de diseño (`CornerCount` es una constante geométrica comentada; el plano y el recorte lejano salen de la proyección). Un rayo que no toca el suelo usa el plano lejano; el recorte al mapa garantiza mínimo ≤ máximo. Test `aa8b3397` antes que feat `ce06d564`. **Sin cambios obligatorios.**
Sugerencia: con un relieve muy alto la caja sobre el plano del pivote puede quedarse corta; disparador: que la 020 o una obra grande la necesite exacta.

## Dependencias
- Depende de: [019b-3](historia-019b-3-camara-en-pantalla.md) (cámara en pantalla, Hecha) y [031](historia-031-subida-con-miles-de-trozos-sucios.md) (el orden que usa el foco).
- Comparte `ValleyView.cs` con 019c, 020, 023b, 023c, 026, 028b-2, 036 y herramientas 017a: en serie.
- Desbloquea: [020](historia-020-faldon-niebla-y-capturas.md).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: orden de subida)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-19 (cierre en lote) · **Evidencias**: 2026-12-19-bateria.md (commit c0f6c8e2), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote del 2026-12-19, aprobado por el usuario: bateria completa PASS (22,9 min); 028b-2 y 031 quedan Implementada (p99 de subida por encima de 2 ms; arreglo decidido: repartir entre fotogramas). Limites de 019c (60 Hz, 25 ms) y medida en el editor confirmados por el usuario el 2026-12-18.

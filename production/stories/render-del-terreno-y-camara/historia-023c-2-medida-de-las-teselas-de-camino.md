# Historia 023c-2: Medida de las teselas de camino en la sonda del valle

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Implementada (2026-12-26, sesión r860; CA-H023c2-3 pendiente de medir en reposo). Antes: Lista (2026-12-25, sesión r810: 2 archivos de producción contados contra `sesion/r810-render-023c`). Nace del hallazgo 4 de la revisión r813 de la [023c](historia-023c-caminos-de-la-partida-en-el-valle.md). Espera a que la 023c esté integrada; en serie con la [041](historia-041-el-faldon-sigue-al-terreno-del-borde.md) y la [020b](historia-020b-niebla-y-gpu-del-terreno.md) (`ValleyView.cs`). La medida pide la máquina en reposo
> **Capa**: Presentación
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: sesion/r860-render-041
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-26

## Contexto
La 023c sube como mucho `road_tiles_per_frame_max` (2) teselas de camino por fotograma. `Generate` cuesta unos 0,65 ms por tesela en Release, o sea unos 1,3 ms por fotograma antes de copiar las muestras y subirlas a la tarjeta. El límite de 2 ms (p99) no está comprobado: la sonda `--valley-probe` solo mide el relieve y los colores.

**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (estado: aprobado), requisitos visuales
**Requisitos**: TR-render-002
**ADR**: ADR-0017 (estado: aprobado), D3 y D7
**Resumen del ADR**: subidas ≤ 2 ms de CPU por fotograma (p99), con tope por fotograma.
**Versión del ADR**: ADR-0017 2026-12-07 (nota posterior 2026-12-16)
**Ensamblado**: Game (herramienta de medida de la 019c, solo con `--valley-probe`)
**APIs de Godot**: Ninguna nueva
**Reglas del manifiesto (esta capa)**:
- Obligatorio: la sonda solo existe con la línea de órdenes.
- Prohibido: cambiar los topes de `data/` para cuadrar la medida.
- Límite: subidas ≤ 2 ms de CPU por fotograma (p99).

## Criterios de aceptación
- [x] (`RoadTileMeasurementTests`; pasada de comprobación) CA-H023c2-1: `ValleyFrameProbe` gana una fase de teselas de camino: marca con `RoadFieldTracker` una diagonal construida de 1 000 m (`RoadFieldSection.Straight`) y cronometra cada `RoadFieldUploadPump.UploadFrame` contra el `Terrain3DView` real, con `CommitTiles` incluido, hasta vaciar la cola. Imprime número de fotogramas, p50, p99 y máximo. (Desde la revisión previa de r860: la primera vuelta, en frío, se imprime aparte y la serie reúne al menos 300 fotogramas de vueltas en caliente.)
- [x] (`Step_TheFirstFrame_…`, `Step_TheColdLap_…`; pasada de comprobación) CA-H023c2-2: la fase mide también el fotograma en que llega la red (`RoadFieldTracker.Update` más la primera subida), y lo imprime aparte.
- [ ] CA-H023c2-3: tres pasadas en Release, 1080p, sin sincronía vertical y con la máquina en reposo; la mediana de los tres p99 se compara con los 2 ms y queda en un informe de `production/informes/rendimiento/`. Si no cumple, se escribe la historia de arreglo en el mismo turno.
- [x] (`Step_WhenItFinishes_LeavesNoTileOfTheSample`; lectura de `ValleyView.UploaderDraw`) CA-H023c2-4: sin `--valley-probe` no cambia nada; al acabar la fase no quedan teselas de la muestra en el terreno.

## Notas de implementación
- `PublishedRoadNetwork` tiene constructor `internal`: la sonda usa un rastreador y una bomba propios con secciones, como ya hace con `TerrainUploadPump`.
- `ValleyView.ProbeSetupOf` le pasa los `RoadFieldSettings`, el tope por fotograma y el terreno.

## Fuera de alcance
- Arreglar lo que la medida encuentre. GPU del terreno ([020b](historia-020b-niebla-y-gpu-del-terreno.md)).

## Archivos
- src/Game/Valley/ValleyFrameProbe.cs
- src/Game/Valley/ValleyView.cs

2 archivos de producción.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: salida de la sonda e informe de rendimiento.
**Fallo inicial** (con firmas que compilan): `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~RoadTileMeasurementTests"` → 4 fallan de 4; p. ej. `Sample_IsABuiltDiagonalOfAKilometre…`: `Assert.Equal() Failure · Expected: Built · Actual: None`; `Step_TheFirstFrame…`: `Assert.False() Failure · Expected: False · Actual: True`.
**Verde final**: `dotnet test TheGrass.sln --filter "Category!=Slow"` → 2527 (Presentation, tras los arreglos de la revisión previa) y 10077 (Simulation, 5 omitidos) pasan, 0 fallan; `src/Game` compila sin avisos; formato de los archivos tocados limpio; premisas sin hallazgos.
**Archivos**: `src/Presentation/View/RoadTileMeasurement.cs` (nuevo, la fase sin Godot), `ValleyFrameProbe.cs`, `ValleyView.cs`. Uno más de los 2 previstos, para que la fase tenga tests (`RoadTileMeasurementTests`).
**Además (T1 del triaje 2026-12-26)**: la sonda ya no fuerza un refresco de mips cada 8 fotogramas; mientras mide, el valle no sube nada (`OwnsTheTerrainUploads`) y los fotogramas de mips son los que pide la propia bomba, a su cadencia real (la nota de CA-H037-2-6 «el coste, no la cadencia» queda superada).
**Pasada de comprobación** (NO vale para CA-H023c2-3: Debug, ventana 1920×1080, otra sesión compilando): subidas 147 fotogramas = 128 de trozos (p99 1,97 ms) + 19 de mips (p50 2,76, máx. 3,82 ms); teselas 34 fotogramas, p50 1,13 ms, p99 = máx. = primero 6,50 ms; llegada de la red 8,94 ms.
**CA-H023c2-3: PENDIENTE** (máquina en reposo). Qué hacer: tres pasadas `-- --valley-probe` en Release, 1080p; comparar la mediana de los tres p99 de «road tiles UploadFrame» con 2 ms; informe en `production/informes/rendimiento/`; si no cumple, historia de arreglo en el mismo turno. Se compara el p99 de «road tiles … warm laps»; la vuelta en frío se anota aparte. Qué mirar: los fotogramas de mips frente a 2 ms (CA-H037-2-6).
**Visto en la pasada, ajeno a esta historia**: 432 B de mediana reservados por fotograma en reposo (48 B el 2026-12-19, historia 035); siguen igual sin la comprobación del faldón, así que no los trae la 041. Origen sin localizar. Destino: [043](historia-043-reservas-por-fotograma-del-valle-en-reposo.md).
**Arreglo de la revisión previa (H2, 2026-12-26)**. Fallo inicial (firmas que compilan): `--filter "FullyQualifiedName~RoadTileMeasurementTests"` → 3 fallan de 5; p. ej. `Step_TheFirstFrame…`: `Assert.Empty() Failure: Collection was not empty`. Verde: 5 de 5. Pasada de comprobación (no vale para CA-H023c2-3): en frío, llegada 4,43 ms y primera subida 3,09 ms; en caliente, 306 fotogramas, p50 0,41, p99 0,47 y máximo 2,23 ms.

## Revisión de código
Fecha: 2026-12-26 · Veredicto: APPROVED (autorrevisión; la independiente es de la principal) · Archivos: `RoadTileMeasurement.cs`, `ValleyFrameProbe.cs`, `ValleyView.cs`, `RoadTileMeasurementTests.cs`
- Sin cambios obligatorios ni sugerencias. TDD: `71148521` (test) antes del `feat`. Sin `--valley-probe` no cambia nada: `UploaderDraw` solo retiene si la sonda existe y está midiendo.
- Tras la revisión previa de r860: vueltas en caliente (H2) y comentario de lo que retiene el valle mientras mide, solo los trozos del terreno (H4).
- Excepción de tamaño: `ValleyFrameProbe.cs` ya pasaba de 300 líneas; la lógica de la fase nueva vive en `Presentation` y la sonda solo gana el cronometrado e impresión.

## Dependencias
- Depende de: [023c](historia-023c-caminos-de-la-partida-en-el-valle.md) integrada.
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

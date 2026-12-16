# Historia 021: Cota máxima del agua por trozo hacia la cámara

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/render-del-terreno-y-camara-021-cota-del-agua-para-la-camara
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-13

## Contexto
**Condición previa** (cumplida): las carpetas de cámara (historia 007). Escribe un archivo nuevo en `src/Simulation/Water/`, de la épica de hidrología, y otro en `src/Simulation/Publication/`.
**Especificación**: `docs/10-sistemas/interfaz/camara-y-controles/especificacion.md` (estado: aprobado), reglas 1 y 5
**Pruebas**: `docs/10-sistemas/interfaz/camara-y-controles/pruebas.md` (estado: borrador): CA-13, CA-13b con la publicación real
**Requisitos**: TR-camara-006
**ADR**: ADR-0017 (estado: aprobado), D12; ADR-0010 (estado: aprobado); ADR-0029 (estado: aprobado), D3 (publicación) y D4
**Resumen del ADR**: la cota máxima de superficie por trozo de agua se publica como columna; la cámara usa la mayor de los trozos bajo ella y sus vecinos.
**Versión del ADR**: ADR-0017 2026-12-07
**Ensamblado**: Simulation y Presentation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: conservador: la cámara nunca queda bajo el agua.
- Prohibido: lecturas de la GPU añadidas; publicar cambiando estado.
- Límite: sin recorrer celdas al publicar.
**Comprobado en el código (2026-12-13)**: el resumen con su retraso de R pasos es `WaterPublication.Summary` (hidrología 015), nulo antes del primer paso; `ChunkWater` trae `MaxSurface` y `WetCells`; las filas de estado se añaden con `PublicationWriter.Add<T>` (también en una publicación entre pasos).

## Criterios de aceptación
- [x] GIVEN agua en un trozo THEN la vista conoce su cota máxima tras la publicación; un trozo seco no limita.
- [x] `IWaterSurfaceView` devuelve la mayor de los trozos bajo el punto y sus vecinos.
- [x] La publicación no cambia el hash.
- [x] GIVEN el publicador registrado en un `PublisherRegistry` de prueba THEN las filas llegan también en una publicación entre pasos, y un trozo que se seca deja de limitar en la siguiente.

## Notas de implementación
- El publicador recibe el `WaterChunkSummary` vigente por una función de solo lectura que le da quien lo monta. Un trozo seco es `WetCells` = 0.
- Tras cargar, `Summary` es nulo hasta el primer paso, y una partida cargada en pausa no tendría límite de agua. `[PREGUNTA: aplicada la recomendada: el montaje (018) da entonces el primer resumen pendiente, que es el que se publicará; el publicador no distingue el origen]`
- La «columna» de ADR-0017 D12 se publica como filas de estado (una por trozo con agua), no como trozo de capa (`AddChunk` exige 1024 valores).
- El registro en `GameSession` es de montaje 018 (CA-MON018-4): aquí se prueba con un registro de prueba.

## Fuera de alcance
- Dibujar el agua.

## Archivos
- src/Simulation/Water/WaterCeilingPublisher.cs (nuevo)
- src/Simulation/Publication/ChunkWaterCeilingRow.cs (nuevo: `Presentation` solo lee tipos de `Publication`, ADR-0011)
- src/Presentation/View/WaterCeilingMirror.cs (nuevo)
- src/Presentation/View/TerrainHeightSampler.cs (refactor: su constante de unidades por metro pasa a `internal`)
- tests/Simulation.Tests/Water/WaterCeilingPublisherTests.cs (nuevo)
- tests/Presentation.Tests/View/WaterCeilingMirrorTests.cs (nuevo)

4 archivos de 6, sin contar los de test.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: tests xUnit escritos antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `09a28c5d`, CS0246 (`WaterCeilingPublisher`, `WaterCeilingMirror` y `ChunkWaterCeilingRow` no existen). `16fa2c02` ajusta el test a la fila en `Publication` con unidades enteras.
**Verde final** (lo rellena /dev-story): `aed7d5f6`; `dotnet format` limpio; rápidas en verde (Presentation 1262, Simulation 7199) y lentas de `Water` (17). Tras el refactor se repitió Presentation. Sin soak (encargo de la sesión).

## Revisión de código
Fecha: 2026-12-13 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `WaterCeilingPublisher.cs`, `ChunkWaterCeilingRow.cs`, `WaterCeilingMirror.cs`, `TerrainHeightSampler.cs` y sus tests
1. El resumen cuenta como mojada cualquier película de agua, y `MaxSurface` es la cota de la celda mojada más alta del trozo: con lluvia sobre una ladera, la cota de un trozo es casi la de su punto más alto — Consecuencia: en una tormenta la cámara y el pivote pueden subir hasta la mayor cota de los nueve trozos, lejos del suelo que miran (es lo conservador de ADR-0017 D12) — Propuesta: deuda (disparador: montaje 018, verlo con lluvia en el valle real; si molesta, el resumen de hidrología daría la cota solo con lámina visible)

## Dependencias
- Depende de: production/stories/render-del-terreno-y-camara/historia-012-limites-de-suelo-y-agua.md (pendiente; define `IWaterSurfaceView`), production/stories/hidrologia/historia-002-estado-y-contratos.md y production/stories/hidrologia/historia-015-procesos-del-paso-y-hash.md (implementadas)
- Desbloquea: production/stories/montaje/historia-018-agua-en-la-raiz.md

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria-b.md (commit 41d9ed06), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: sin parte visible propia: la comprobacion visual queda DEFERRED a render 019 (decision del usuario 2026-12-16); decisiones aceptadas en bloque

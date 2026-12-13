# Historia 021: Cota máxima del agua por trozo hacia la cámara

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Bloqueada — espera a la 012 (y por ella 008 y 007)
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/render-del-terreno-y-camara-021-cota-del-agua-para-la-camara
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-13

## Contexto
**Condición previa**: las carpetas de cámara (historia 007). Escribe un archivo nuevo en `src/Simulation/Water/`, de la épica de hidrología.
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
- [ ] GIVEN agua en un trozo THEN la vista conoce su cota máxima tras la publicación; un trozo seco no limita.
- [ ] `IWaterSurfaceView` devuelve la mayor de los trozos bajo el punto y sus vecinos.
- [ ] La publicación no cambia el hash.
- [ ] GIVEN el publicador registrado en un `PublisherRegistry` de prueba THEN las filas llegan también en una publicación entre pasos, y un trozo que se seca deja de limitar en la siguiente.

## Notas de implementación
- El publicador recibe el `WaterChunkSummary` vigente por una función de solo lectura que le da quien lo monta. Un trozo seco es `WetCells` = 0.
- Tras cargar, `Summary` es nulo hasta el primer paso, y una partida cargada en pausa no tendría límite de agua. `[PREGUNTA: aplicada la recomendada: el montaje (018) da entonces el primer resumen pendiente, que es el que se publicará; el publicador no distingue el origen]`
- La «columna» de ADR-0017 D12 se publica como filas de estado (una por trozo con agua), no como trozo de capa (`AddChunk` exige 1024 valores).
- El registro en `GameSession` es de montaje 018 (CA-MON018-4): aquí se prueba con un registro de prueba.

## Fuera de alcance
- Dibujar el agua.

## Archivos
- src/Simulation/Water/WaterCeilingPublisher.cs (nuevo)
- src/Presentation/View/WaterCeilingMirror.cs (nuevo)
- tests/Simulation.Tests/Water/WaterCeilingPublisherTests.cs (nuevo)
- tests/Presentation.Tests/View/WaterCeilingMirrorTests.cs (nuevo)

2 archivos de 6, sin contar los de test.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: tests xUnit escritos antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/render-del-terreno-y-camara/historia-012-limites-de-suelo-y-agua.md (pendiente; define `IWaterSurfaceView`), production/stories/hidrologia/historia-002-estado-y-contratos.md y production/stories/hidrologia/historia-015-procesos-del-paso-y-hash.md (implementadas)
- Desbloquea: production/stories/montaje/historia-018-agua-en-la-raiz.md

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

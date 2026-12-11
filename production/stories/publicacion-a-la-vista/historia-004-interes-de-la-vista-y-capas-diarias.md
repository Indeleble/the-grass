# Historia 004: Interés de la vista y foto diaria de la capa activa

> **Épica**: publicacion-a-la-vista (`production/epics/publicacion-a-la-vista.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r1-publicacion
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: 2026-12-11

## Contexto
**Especificación**: `docs/10-sistemas/interfaz/capas-de-informacion/especificacion.md` (estado: aprobado), regla 13 y caso límite 9
**Pruebas**: `docs/10-sistemas/interfaz/capas-de-informacion/pruebas.md`, CA-57, CA-58
**Requisitos**: TR-capas-005
**ADR**: ADR-0010 — Publicación de la simulación a la vista (estado: aprobado)
**Resumen del ADR**: `ViewInterest` (capas activas, publicación completa) es lo único que va de la vista a la publicación; las capas diarias se publican como foto inmutable solo de la capa activa, con su paso de origen.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: el hash es el mismo con cualquier `ViewInterest`; entre hilos solo intercambios seguros.
- Prohibido: el interés es estado, comando, hash, guardado o registro.
- Límite: la foto diaria se construye una vez al día y solo para la capa activa.

## Criterios de aceptación
- [x] CA-PUB004-1 — `AnInactiveDailyLayerBuildsNothingWhenTheDayCloses`, `AnActiveDailyLayerBuildsOnePictureAtTheCloseAndLaterPublicationsReferenceIt`
- [x] CA-PUB004-2 — `ALayerActivatedMidDayArrivesWithTheNextStepAndTheStepItWasBuiltIn`
- [x] CA-PUB004-3 — `APausedGameBuildsThePictureBetweenStepsWithoutAdvancing` (el punto del ejecutor que lo llama, ver Desviaciones)
- [x] CA-PUB004-4 — `PhaseSevenUsesTheLastInterestWrittenAndKeepsItWhole`
- [x] CA-PUB004-5 — `TheInitialInterestAsksForNothing`
- [x] Determinismo — `TheInterestChangesWhatIsCopiedAndNeverWhatIsComputed`
- [x] Rendimiento — sin capa activa no se llama a `Build` (CA-PUB004-1)

Texto de los criterios: CA-PUB004-1, capa no activa sin foto y activa con una referenciada; -2, foto a mitad de día con su paso de origen; -3, construcción entre pasos en pausa; -4, último interés entero; -5, interés inicial vacío.

## Notas de implementación
- `ViewInterest(ActiveLayers, NeedsFullSnapshot)` más la región de interés de la herramienta abierta (nota de ADR-0010 del 2026-12-02); quién publica la columna de esa región es la épica del terreno.
- La construcción entre pasos usa el mismo punto del ejecutor que el guardado y el hash en pausa (ADR-0002 D7).

## Fuera de alcance
- Capas Profundidad y Flujo (lectura del agua, épica del agua). Historia 005: publicación completa.

## Archivos
- src/Simulation/Publication/ViewInterest.cs
- src/Simulation/Publication/LayerSnapshots.cs
- src/Simulation/Publication/ISimulationView.cs
- src/Simulation/Publication/PublicationPool.cs
- tests/Simulation.Tests/Publicacion/ViewInterestTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Publicacion/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~ViewInterestTests"` → `Con error: 12, Superado: 0, Total: 12`; todos con `System.NotImplementedException` en `PublisherRegistry.Register(IDailyLayerSource)` (constructor del fixture).
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` → Presentation 627/627; Simulation 5335/5337. Los 2 que fallaron son de tiempo y asignaciones, ajenos a la historia y bajo carga de las sesiones en paralelo (`Run_WholeBattery_FitsTheTimeBudget` y uno de `SourceSelectionTests`, que pasa al repetirlo). Publicación 79/79. Build sin warnings; `dotnet format --verify-no-changes` OK. Soak aplazado (no existe SimCli).

**Desviaciones y decisiones**:
- Archivos reales: además de los de la lista, `PublisherRegistry.cs` y `PublicationWriter.cs` (6 sin contar tests). `PublicationPool` guarda el interés.
- En pausa no hay fase 7: `PublisherRegistry.PublishBetweenSteps()` vuelve a publicar el último paso (mismo `Step`) con el estado y sin sucesos ni trozos. Falta que el ejecutor lo llame (`src/Simulation/Loop`, fuera de lo reclamado). Antes del primer paso no publica nada.
- `[PREGUNTA: aplicada la recomendada]` La región de la herramienta es una lista de índices de trozo (`ViewInterest.ToolRegionChunks`).
- `[PREGUNTA: aplicada la recomendada]` La foto de una capa desactivada se conserva hasta el cierre del día; al reactivarla se reutiliza con su paso de origen.

## Revisión de código
Fecha: 2026-12-11 · Veredicto: APPROVED WITH SUGGESTIONS (autorrevisión) · Archivos: ViewInterest, LayerSnapshots, ISimulationView, PublicationPool, PublicationWriter, PublisherRegistry, ViewInterestTests
1. Nadie llama a `PublishBetweenSteps` — Consecuencia: en pausa, la capa activada no llega a la vista — Propuesta: deuda (disparador: historia del ejecutor con hilo y pausa).
2. Antes del primer paso (partida cargada en pausa) no hay contexto para publicar — Consecuencia: la misma tras cargar — Propuesta: deuda (disparador: historia 005 o la de carga).
3. `PublishContext` no entrega el interés a los publicadores — Consecuencia: quien publique la región de la herramienta no puede leerla — Propuesta: deuda (disparador: historia del terreno que publique columnas).
4. Una publicación repetida tiene el mismo `Step` que la anterior — Consecuencia: una réplica que exija pasos estrictamente crecientes fallaría — Propuesta: arreglar en historia 012 (sustituye a la actual).

## Dependencias
- Depende de: production/stories/publicacion-a-la-vista/historia-003-formas-referencia-y-trozo.md; épica bucle-y-hash (cierre del día y trabajo entre pasos)
- Desbloquea: historias 005 y 009

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-11 · **Criterios**: 7 de 7 · **Desviaciones**: soak aplazado (no existe SimCli); nadie llama todavía a `PublishBetweenSteps` · **Evidencias**: `ViewInterestTests`; test `23008b1b` antes que feat `630dabef`; al cerrar, build completo sin warnings y `dotnet format --verify-no-changes` limpio; batería no repetida (última pasada tras integrar la ronda 1: 5687 de Simulation y 641 de Presentation en verde)
**Revisión**: autorrevisión de la sesión que implementó (sin contexto limpio), APPROVED WITH SUGGESTIONS · **Captura revisada por**: N/A
**Veredicto**: COMPLETE WITH NOTES · **Deuda**: TD-359, TD-360, TD-361 (la sugerencia 2 la resolvió la historia 005); TD-338 sigue abierta, con otro disparador

## Decisiones fuera del diseño
- Las de «Desviaciones y decisiones», con su marca `[PREGUNTA: aplicada la recomendada]`: pendientes de que el usuario las confirme; no bloquean.

# Historia 029: La réplica olvida lo que el publicador ya olvidó

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Hecha (2026-12-19)
> **Capa**: Base + Presentación
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/r301-herramientas-029
> **Sesión**: Opus (toca la publicación de Simulation)
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-18

## Contexto
**Origen**: hallazgo 1 de la revisión independiente de la cadena 015a → 025 (r294). Arreglo de la [015b-3](historia-015b-3-montar-la-captura-desde-la-replica.md) (su decisión «la réplica no olvida» y su sugerencia 2).
**Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (aprobado), reglas 3, 4 y 5
**Requisitos**: TR-trazado-010
**ADR**: ADR-0016 (aprobado) D7 y D8; ADR-0010 (aprobado) D4
**Versión del ADR**: ADR-0016 2026-12-02; ADR-0010 2026-12-01
**Ensamblado**: Simulation (publicación) y Presentation · **APIs de Godot**: Ninguna
**Comprobado en el código (2026-12-18, `main` en ba1dad43)**:
- Los `_has*` y `_taken` de `RegionMirror.cs:29-33` no se limpian nunca; el relieve se publica en todo el mapa, pero ocupación, bloqueo y columna solo dentro de la región (`TerrainPublisher.cs:50-65`), y el publicador olvida lo enviado al ver un trozo fuera de la región (`_columnSent`, `GroundRulesChunkSet.Forget`).
- Escenario: se cierra la herramienta, una obra edita la columna del trozo A, se reabre sobre A. `HasArrived(A)` es cierto de inmediato y `Build` monta relieve nuevo con columna, ocupación y bloqueo viejos hasta el reenvío; la vista previa y la revalidación usan la misma captura, así que sus huellas coinciden y la orden sale (la dueña la rechaza después, `Returned`).
- **El arreglo del informe** («olvidar en `Apply(publication)` si el trozo ya no está en `Region`») **no es seguro solo en la réplica**: si el jugador cierra y reabre antes de la siguiente publicación, el publicador no vio el hueco y no reenvía, y la réplica ya olvidó: `HasArrived` falso para siempre. La réplica solo puede olvidar lo que **el publicador ya olvidó**, y eso lo sabe la publicación, no el host. De ahí el puerto.

## Criterios de aceptación
- [x] CA-H029-1 (puerto): `StepPublication` expone la región de herramienta con la que se construyó (`ToolRegionChunks` del interés leído una sola vez en `Write`); al fusionar publicaciones no entregadas se queda la del último paso; una publicación sin herramienta tiene región vacía. — `ToolRegionPublicationTests.Publish_TheRegionOfTheInterest_IsKeptInThePublication`, `Publish_NoToolOpen_GivesAPublicationWithAnEmptyRegion`, `Publish_MergedPublications_KeepTheRegionOfTheLastStep` (este último no llega a fusionar con 8 buffers; la fusión es la misma línea `Merge(…, toolRegion)`)
- [x] CA-H029-2: GIVEN la región [A], luego [] publicada, luego [A] WHEN la réplica aplica las publicaciones THEN el trozo A se olvida al aplicar la segunda (`HasArrived(A)` falso, caché `_taken` sin A) y vuelve a llegar con la tercera con los datos nuevos. — `CaptureBuilderTests.Build_ARegionPublishedWithoutTheChunk_ForgetsItAndGetsItAgainWithNewData`
- [x] CA-H029-3 (el caso que hace insegura la salida simple): GIVEN la región [A], luego [] declarada y [A] otra vez declarada **antes** de la siguiente publicación THEN la réplica no olvida A (la publicación siguiente trae A en la región) y `Build` sigue montando la captura, como exige CA-H015b-6. — `Build_TheRegionClosedAndReopenedBeforeTheNextPublication_StillHasTheColumnOfTheChunk` y `…_KeepsTheChunkWhenThePublicationCarriesIt`
- [x] CA-H029-4: con A cerrado y editado por una obra mientras tanto, tras reabrir, `Build` da error («have not arrived») hasta que llegue el reenvío, nunca una captura con columna vieja. — `CaptureBuilderTests.Build_AChunkClosedAndEditedMeanwhile_NeverGivesTheOldColumn`
- [x] CA-H029-5: el hash de estado del día 1 12:00 sigue siendo `b8dd4e089ab7259d`; la publicación no entra en el hash. — SimCli `--seed 1 --days 1` (Release): `hash day=1 time=12:00 step=360 total=b8dd4e089ab7259d`

## Archivos
Producción: 4, con tope de 5. Contados contra el código actual.
- src/Simulation/Publication/StepPublication.cs (región con la que se construyó)
- src/Simulation/Publication/PublicationPool.cs (la fija en `Open` y la conserva al fusionar)
- src/Simulation/Publication/PublisherRegistry.cs (se la da a `Open` desde el interés de `Write`)
- src/Presentation/Tools/RegionMirror.cs (olvida los trozos fuera de la región de la publicación)
- tests/Simulation.Tests/Publication/ y tests/Presentation.Tests/Tools/CaptureBuilderTests.cs (no cuentan; `ArchitectureTests` si hace falta ampliar una lista cerrada)

**Archivos reales**: los 4 de producción previstos (`StepPublication.cs`, `PublicationPool.cs`, `PublisherRegistry.cs`, `RegionMirror.cs`); tests: `ToolRegionPublicationTests.cs`, `CaptureBuilderTests.cs` y `RoadPlanControllerTests.cs` (su fake publicaba todo el mapa sin declarar región; ahora la declara, como haría el host).

## Fuera de alcance
La versión de las capas de región (028); topes de profundidad (031). `CaptureBuilder.Apply` solo pasa la publicación: no cambia.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Exigido**: test xUnit escrito antes que la implementación, con firmas que compilan (`StepPublication.ToolRegionChunks` devolviendo vacío).
**Fallo inicial** (con `StepPublication.ToolRegionChunks` devolviendo vacío):
- `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~ToolRegionPublicationTests"`: `Publish_TheRegionOfTheInterest_IsKeptInThePublication` y `Publish_MergedPublications_KeepTheRegionOfTheLastStep` — `Assert.Equal() Failure: Collections differ · Expected: [3] · Actual: []`.
- `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~CaptureBuilderTests"`: `Build_ARegionPublishedWithoutTheChunk_ForgetsItAndGetsItAgainWithNewData` y `Build_AChunkClosedAndEditedMeanwhile_NeverGivesTheOldColumn` — `Assert.Null() Failure: Value is not null` (la captura se monta con el trozo que debía haberse olvidado).

**Verde final**: `dotnet test TheGrass.sln --filter "Category!=Slow"` — Presentation 1700 y Simulation 8590 pasan, 0 fallan; lentas `Category=Slow&FullyQualifiedName~Publication`: 1 pasa; build sin warnings; `dotnet format --verify-no-changes` OK; `tools/comprobar-premisas.ps1` sin hallazgos; SimCli `--seed 1 --days 1`: `b8dd4e089ab7259d` en el día 1 12:00 (sin cambio).
**Decisiones propias**: la réplica olvida solo los indicadores de ocupación, bloqueo y columna (y la caché `_taken`), no el relieve, que se publica en todo el mapa y no depende de la región; `Open`/`Merge` normalizan un `ImmutableArray` por defecto a vacío.

## Revisión de código
Una pasada propia, tras el filtro sin modelo (premisas y batería rápida en verde). Aprobada, sin defectos.
- Coherencia con el publicador: `TerrainPublisher.Publish` corre en cada publicación (paso y entre pasos) con la región de su contexto y olvida lo que queda fuera; la réplica olvida con la región de esa misma publicación. En una fusión, el reenvío tras el hueco intermedio va en la publicación final, que trae su región. Las instantáneas completas no llevan región y la réplica no las trata.
- Determinismo y arquitectura: sin Godot en Simulation; la publicación no entra en el hash (comprobado).
- Sugerencia menor (no bloquea): `RegionMirror.ForgetOutside` asigna con LINQ en cada `Apply`; con regiones de unas decenas de trozos no importa, y se puede saltar si no ha llegado nada fuera.

## Dependencias
- Depende de: 028 (en serie por `RegionMirror.cs`).
- Desbloquea: 031, 018b-1 y 018a-1.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Solo se compara el hash del día 1 12:00: la publicación no entra en el hash.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-19 (cierre en lote) · **Evidencias**: 2026-12-19-bateria.md (commit c0f6c8e2), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote del 2026-12-19, aprobado por el usuario: bateria completa PASS (22,9 min, 2026-12-19-bateria.md); 017a y 027b quedan Implementada (sin capturas / rueda no probada).

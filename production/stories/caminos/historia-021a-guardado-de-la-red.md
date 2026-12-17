# Historia 021a: Guardado y hash de la red de caminos

> **Épica**: caminos (`production/epics/caminos.md`)
> **Estado**: Hecha (2026-12-17)
> **Capa**: Funcionalidad
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: sesion/r226-caminos-021a
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-17

## Contexto
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobado), «Pendiente de arquitectura»
**Pruebas**: `pruebas.md` (en borrador), CA-55 (la parte de la red)
**Requisitos**: TR-cam-011
**ADR**: ADR-0012 — Guardado (aprobado); ADR-0002 D11; ADR-0006 (aprobado); ADR-0029 — raíz de composición (aprobado)
**Resumen del ADR**: cada dueño guarda sus secciones; los índices derivados se reconstruyen.
**Versión del ADR**: la vigente al empezar
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Comprobado en el código (2026-12-16)**: `RoadNetwork` es `partial`, tiene `WriteState<TContent>(writer, types)` (tablas, tipo por `ContentRefColumn`, estado, encargo y reemplazo de cada tramo) y **no** implementa `IHashableState` ni `ISavableState`. Los ejes (`_axes`) y el índice por trozo (`_chunks`) son derivados.
**Reglas del manifiesto (esta capa)**:
- Obligatorio: `ISavableState`; nombres en inglés.
- Prohibido: guardar derivados.

## Criterios de aceptación
- [x] CA-C021a-1: `RoadNetwork` implementa `ISavableState` con `SystemId` propio (`roads.network`) y su hash son los bytes del `WriteState<TContent>` que ya existe. — `SystemId_IsThatOfTheNetwork`, `Hash_IsTheBytesOfTheTypedExport`, `ExportAndSnapshot_AreTheBytesOfTheHash`
- [x] CA-C021a-2 (CA-55, la red): GIVEN tramos en cada `RoadSectionState`, uno Bloqueado, uno cortado, uno con arco, uno en sustitución y uno con encargo de terraformación WHEN se exporta e importa THEN nodos, tramos, trazos, condición (con lo que haga falta para volver del Bloqueado), encargo y reemplazo son iguales. — `RoundTrip_GivesTheSameSections`, `RoundTrip_GivesTheSameNodes`, `RoundTrip_ABlockedSectionReturnsWhereItCameFrom`
- [x] CA-C021a-3: tras `RebuildDerived`, `Axis` de cada tramo y `SectionsInChunk` de cada trozo devuelven lo mismo que antes de guardar. — `RebuildDerived_GivesTheSameAxes`, `RebuildDerived_GivesTheSameChunks`, `RebuildDerived_OverANetworkInUse_KeepsNothingOfIt`, `RoundTrip_TheRoadsKeepTheirSections`
- [x] CA-C021a-4: tras cargar, el siguiente camino, nodo y tramo reciben los mismos identificadores que sin guardar. — `AfterLoading_TheNextIdsAreThoseWithoutSaving`
- [x] CA-C021a-5: una referencia a un tipo de camino ausente sigue la política de IDs ausentes. — `MissingRoadType_IsRecordedByTheResolverAndRefusesTheSection`, `RenamedRoadType_LoadsUnderItsNewName`
- [x] CA-C021a-6: una sección truncada o de una versión posterior se rechaza con `InvalidDataException`. — `TruncatedSection_AtAnyLength_IsRejected`, `UnreadableVersion_IsRejected`, `RejectedSection_ChangesNothing`

## Hash montado
No lo cambia: caminos no está en la raíz hasta [montaje 019a](../montaje/historia-019a-red-y-comandos-de-caminos-en-la-raiz.md). El soak solo se compara.

## Notas de implementación
- El registro en la raíz es de montaje 019a.
- Los pilares de una pasarela no entran: son de la [029c](historia-029c-pasarela-pilares-en-el-tramo.md), de la épica pasarelas, que ampliará esta sección subiendo su versión.

## Fuera de alcance
- Uso, barro, agua de sitio y rejilla (021b). El colono que cruza (rutas).

## Archivos (2 de producción)
- src/Simulation/Roads/RoadNetwork.Saving.cs (nuevo)
- src/Simulation/Roads/RoadNetwork.cs
- tests/Simulation.Tests/Roads/RoadNetworkSavingTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit antes que la implementación; /soak-test cuando haya línea base.
**Fallo inicial**: `dotnet test TheGrass.sln --filter "FullyQualifiedName~RoadNetworkSavingTests"`, con firmas que compilan y sin comportamiento: 17 de 18 en rojo por aserción (el que pasaba comparaba dos exportaciones vacías y ya exige `NotEmpty`).
- `SystemId_IsThatOfTheNetwork`: `Assert.Equal() Failure: Strings differ` — Expected: "roads.network", Actual: ""
- `AfterLoading_TheNextIdsAreThoseWithoutSaving`: `Assert.Equal() Failure: Values differ` — Expected: (3, 31, 17), Actual: (1, 1, 1)
- `RebuildDerived_GivesTheSameAxes`: `Assert.Equal() Failure: Collections differ` — Actual: []
- `MissingRoadType_IsRecordedByTheResolverAndRefusesTheSection`: `Assert.Throws() Failure: No exception was thrown` — Expected: InvalidDataException
**Verde final** (código en `bd85b3da`):
- `dotnet test TheGrass.sln --filter "Category!=Slow"`: 9635 pasan, 0 fallan (8158 de Simulation, 1477 de Presentation).
- `dotnet test tests/Simulation.Tests --filter "Category=Slow&FullyQualifiedName~Roads"`: 3 pasan, 0 fallan.
- `dotnet format TheGrass.sln --verify-no-changes`: sin cambios. `tools/comprobar-premisas.ps1`: sin hallazgos.

## Decisiones propias
- La red que se guarda se crea con `RoadNetwork.Create(..., types)`; el constructor de antes sigue y, sin tabla de tipos, `WriteState(writer)` lanza `InvalidOperationException` (`RoadNetwork.Saving.cs`).
- La tabla de contenido de los tipos de camino se llama `road_types` en la carga.
- Los tramos de cada camino (`SectionsOf`) se tratan como derivados, igual que ejes y trozos: se rehacen en `RebuildDerived`.

## Revisión de código
Fecha: 2026-12-17 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `RoadNetwork.Saving.cs`, `RoadNetwork.cs`, `RoadNetworkSavingTests.cs`
Sin cambios obligatorios. ADR-0012: cumple. TDD: `8be40ba2` antes que `bd85b3da`. Sin Godot ni fuentes de azar.
1. Ninguna tabla `road_types` está registrada aún en la carga de la partida — Consecuencia: al montar la red en la raíz, todo guardado con caminos se rechazaría por contenido ausente — Propuesta: deuda (disparador: montaje 019a, que registra la tabla en el `ContentIdResolver` y prueba la carga de la partida).
2. El constructor público de `RoadNetwork` da una red que no puede calcular su hash — Consecuencia: si la raíz la crea con `new`, falla en el primer hash — Propuesta: deuda (disparador: montaje 019a, que la crea con `RoadNetwork.Create`).

## Dependencias
- Depende de: ninguna sin hacer. Hechas: 010b-2, 010b-3 y `guardado-y-carga` 007. **No** depende de la 029c.
- Desbloquea: [montaje 019a](../montaje/historia-019a-red-y-comandos-de-caminos-en-la-raiz.md), 022.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-17 (cierre en lote) · **Evidencias**: 2026-12-17-bateria-b.md (commit 847f69fc), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote 2026-12-17 (bateria-b PASS).

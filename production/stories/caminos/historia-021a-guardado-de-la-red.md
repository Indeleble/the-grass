# Historia 021a: Guardado y hash de la red de caminos

> **Épica**: caminos (`production/epics/caminos.md`)
> **Estado**: En curso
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
- [ ] CA-C021a-1: `RoadNetwork` implementa `ISavableState` con `SystemId` propio (`roads.network`) y su hash son los bytes del `WriteState<TContent>` que ya existe.
- [ ] CA-C021a-2 (CA-55, la red): GIVEN tramos en cada `RoadSectionState`, uno Bloqueado, uno cortado, uno con arco, uno en sustitución y uno con encargo de terraformación WHEN se exporta e importa THEN nodos, tramos, trazos, condición (con lo que haga falta para volver del Bloqueado), encargo y reemplazo son iguales.
- [ ] CA-C021a-3: tras `RebuildDerived`, `Axis` de cada tramo y `SectionsInChunk` de cada trozo devuelven lo mismo que antes de guardar.
- [ ] CA-C021a-4: tras cargar, el siguiente camino, nodo y tramo reciben los mismos identificadores que sin guardar.
- [ ] CA-C021a-5: una referencia a un tipo de camino ausente sigue la política de IDs ausentes.
- [ ] CA-C021a-6: una sección truncada o de una versión posterior se rechaza con `InvalidDataException`.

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
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: ninguna sin hacer. Hechas: 010b-2, 010b-3 y `guardado-y-carga` 007. **No** depende de la 029c.
- Desbloquea: [montaje 019a](../montaje/historia-019a-red-y-comandos-de-caminos-en-la-raiz.md), 022.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

# Historia 020a: Adaptadores de los puertos de terraformación

> **Épica**: montaje (`production/epics/montaje.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/r229-montaje-020a
> **Sesión**: normal
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-17

## Contexto
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (aprobado), reglas 5 y 14
**Requisitos**: TR-terra-002
**ADR**: ADR-0029 (aprobado), D1 y D7; ADR-0008, ADR-0015 (aprobados)
**Resumen del ADR**: cada puerto de un sistema que aún no existe tiene un neutro anotado; se sustituyen uno a uno en la raíz.
**Versión del ADR**: ADR-0029 2026-12-12
**Ensamblado**: Simulation (`src/Simulation/Session/`)
**APIs de Godot**: Ninguna
**Comprobado en el código (2026-12-16)**: no tienen implementación en `src/`: `INearestFreeCell`, `IStockpileWater`, `IAutomaticStockpileGround`, `IExcavatedSoil`, `IStockpileObstacles`, `IStockpileHaulage`, `IRoadFootprintReader`. `ApplySegmentHandler` deposita lo excavado con `StockpileSurplus`, que necesita los cuatro primeros: sin ellos un desmonte no se aplica. El agua está montada (018). El catálogo de recursos (`data/resources/resources.jsonc`) exige `organic_matter_pct` y `ph` dentro de un rango a la tierra con suelo.

## Criterios de aceptación
- [ ] CA-MON020a-1: `INearestFreeCell`, real. GIVEN un punto y un predicado THEN devuelve la celda libre de menor distancia, con empate por menor índice de celda; con ninguna celda libre devuelve falso.
- [ ] CA-MON020a-2: `IStockpileWater`, real. GIVEN un mundo con el agua de 018 y una lámina sembrada de profundidad conocida en una celda THEN `DepthMm` devuelve esa profundidad, y 0 en una celda seca.
- [ ] CA-MON020a-3: `IAutomaticStockpileGround`, sobre un `IRoadFootprintReader` y los acopios. GIVEN un lector con un tramo en la celda A y un acopio mojado en la B THEN es cierto en A y en B y falso en otra.
- [ ] CA-MON020a-4: neutros en `AbsentPorts`, cada uno con su efecto escrito en la clase y un test: `AbsentExcavatedSoil` (no hay sistema de suelo: devuelve el mínimo de cada atributo leído del catálogo de recursos, y `Lot.Create` de tierra con suelo lo acepta), `AbsentStockpileObstacles` (no hay edificios: `None`), `AbsentStockpileHaulage` (no hay transporte: nadie acarrea) y `AbsentRoadFootprints` (caminos sin montar: ninguna huella, hasta 019a).
- [ ] CA-MON020a-5: `SessionPorts` expone los que puede sustituir un anfitrión o un test, y su `AbsentSystems` nombra los sistemas que faltan por ellos.
- [ ] CA-MON020a-6: con esos adaptadores, un `StockpileSurplus` montado sobre un mundo de la raíz deposita un desmonte sin acopios previos en un acopio automático, y el volumen que entra es el excavado.

## Hash montado
**No lo cambia**: nada se registra todavía en el bucle ni en el hash. El soak solo se compara con la línea base. Si `AbsentSystems` gana nombres y la comparación incluye la cabecera, se renueva con OK del usuario.

## Notas de implementación
- Puede ir antes de terraformación 022a y 022b.
- `[PREGUNTA: aplicada la recomendada — la búsqueda de celda libre es un recorrido simple de la rejilla por distancia dentro del adaptador; la alternativa es implementar antes el índice espacial de ADR-0015, que la sustituirá cuando exista]`.
- `[PREGUNTA: aplicada la recomendada — el neutro de suelo toma el mínimo del rango del catálogo; la alternativa es una clave nueva en data/ con los valores del suelo excavado, que añade esquema y 2 archivos]`.
- `IStoragePort`, `IReservationCarrier` (vaciar lo pisado) e `IExtractionDelivery` (extracción de celda) no entran: un camino sobre terreno sin acopios no los necesita.

## Fuera de alcance
- Registrar comandos, procesos o estados (020b). Caminos (019a). Extracción de celda (con minería).

## Archivos (3 de producción)
- src/Simulation/Session/SessionTerraformingPorts.cs (nuevo)
- src/Simulation/Session/SessionPorts.cs
- src/Simulation/Session/AbsentPorts.cs
- tests/Simulation.Tests/Session/SessionTerraformingPortsTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (firmas compilando, sin comportamiento):
`dotnet test tests/Simulation.Tests --filter "Category!=Slow&(FullyQualifiedName~SessionTerraformingPortsTests|FullyQualifiedName~AbsentPortsTests|FullyQualifiedName~GameSessionTests)"`
```
SessionTerraformingPortsTests.AbsentSystems_NameTheSoilTheRoadsAndTheLogistics [FAIL]
   Assert.Contains() Failure: Item not found in collection
   Collection: ["attributes", "buildings", "campsite", "climate", "founders", ···]
   Not found:  "soil"
AbsentPortsTests.AbsentSystems_WithTheDefaults_ListsEverySystemWithANeutral [FAIL]
   Assert.Equal() Failure: Collections differ at index 6
   Expected: "logistics"
   Actual:   "needs_resources_bridge"
AbsentPortsTests.AbsentSystems_ListsBuildingsUntilItsFourPortsAreReplaced [FAIL]
   Assert.Contains() Failure: Item not found in collection
   Not found:  "buildings"
SessionTerraformingPortsTests.NearestFreeCell_WithNoneFree_SaysSo [FAIL]
   System.NotImplementedException (GridNearestFreeCell.TryFind)
```
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: ninguna sin hacer. Hechas: 010a y 018; terraformación 010a a 010b-2a. **No** espera a terraformación 022a ni 022b.
- Desbloquea: [020b](historia-020b-terraformacion-montada.md).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (No debe cambiar el hash: solo se compara.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

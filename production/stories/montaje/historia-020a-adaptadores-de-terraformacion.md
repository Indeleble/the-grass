# Historia 020a: Adaptadores de los puertos de terraformación

> **Épica**: montaje (`production/epics/montaje.md`)
> **Estado**: Hecha (2026-12-17)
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
- [x] CA-MON020a-1: `INearestFreeCell`, real. GIVEN un punto y un predicado THEN devuelve la celda libre de menor distancia, con empate por menor índice de celda; con ninguna celda libre devuelve falso. — `SessionTerraformingPortsTests.NearestFreeCell_*`
- [x] CA-MON020a-2: `IStockpileWater`, real. GIVEN un mundo con el agua de 018 y una lámina sembrada de profundidad conocida en una celda THEN `DepthMm` devuelve esa profundidad, y 0 en una celda seca. — `SessionTerraformingPortsTests.Water_*`
- [x] CA-MON020a-3: `IAutomaticStockpileGround`, sobre un `IRoadFootprintReader` y los acopios. GIVEN un lector con un tramo en la celda A y un acopio mojado en la B THEN es cierto en A y en B y falso en otra. — `SessionTerraformingPortsTests.Ground_IsTakenByARoadAndByAWetStockpile`
- [x] CA-MON020a-4: neutros en `AbsentPorts`, cada uno con su efecto escrito en la clase y un test: `AbsentExcavatedSoil` (no hay sistema de suelo: devuelve el mínimo de cada atributo leído del catálogo de recursos, y `Lot.Create` de tierra con suelo lo acepta), `AbsentStockpileObstacles` (no hay edificios: `None`), `AbsentStockpileHaulage` (no hay transporte: nadie acarrea) y `AbsentRoadFootprints` (caminos sin montar: ninguna huella, hasta 019a). — `SessionTerraformingPortsTests.ExcavatedSoil_WithoutSoil_*`, `Obstacles_WithoutBuildings_AreNone`, `Haulage_WithoutLogistics_CarriesNothing`, `RoadFootprints_WithoutRoads_AreNone`
- [x] CA-MON020a-5: `SessionPorts` expone los que puede sustituir un anfitrión o un test, y su `AbsentSystems` nombra los sistemas que faltan por ellos. — `SessionTerraformingPortsTests.AbsentSystems_*` y `ExcavatedSoil_OfAHost_TakesThePlaceOfTheNeutral`
- [x] CA-MON020a-6: con esos adaptadores, un `StockpileSurplus` montado sobre un mundo de la raíz deposita un desmonte sin acopios previos en un acopio automático, y el volumen que entra es el excavado. — `SessionTerraformingPortsTests.Surplus_OnAWorldOfTheRoot_LeavesACutInAnAutomaticStockpile`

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
- tests/Simulation.Tests/Session/AbsentPortsTests.cs (listas de neutros y de `AbsentSystems`)
- tests/Simulation.Tests/Session/GameSessionTests.cs (lista de `AbsentSystems`)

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
**Verde final** (2026-12-17):
- `dotnet build TheGrass.sln`: 0 advertencias, 0 errores. `dotnet format TheGrass.sln --verify-no-changes`: sin cambios.
- `dotnet test TheGrass.sln --no-build --filter "Category!=Slow"`: 8214 en Simulation.Tests y 1477 en Presentation.Tests, 0 fallan.
- `dotnet test tests/Simulation.Tests --no-build --filter "Category=Slow&FullyQualifiedName~Session"`: 14, 0 fallan.
- SimCli `--seed 1 --days 1`, detenido tras su primer punto de control: día 1 12:00, paso 360, `total=f0111ffd7b28c296`, igual que `baseline-s1-d30.json`. Soak completo no pasado.

## Desviaciones y decisiones propias
- `AbsentSystems` gana `logistics`, `roads` y `soil`; `buildings` cubre también `StockpileObstacles`. La cabecera de `baseline-s1-d30.json` ya no coincide: renovarla es del usuario (D18). No se ha tocado.
- `SessionPorts.ExcavatedSoil` es nulable: su neutro necesita el catálogo y lo da `ExcavatedSoilFor(resources)`.
- `DepthMm` lee la última lámina publicada, en milímetros enteros hacia abajo; 0 hasta que haya una.

## Dependencias
- Depende de: ninguna sin hacer. Hechas: 010a y 018; terraformación 010a a 010b-2a. **No** espera a terraformación 022a ni 022b.
- Desbloquea: [020b](historia-020b-terraformacion-montada.md).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (No debe cambiar el hash: solo se compara.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Revisión de código
Fecha: 2026-12-17 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `SessionTerraformingPorts.cs`, `SessionPorts.cs`, `AbsentPorts.cs` y sus tests
Sin cambios obligatorios. `comprobar-premisas.ps1`: sin hallazgos.
1. `PublishedStockpileWater` lee la lámina publicada, que solo se pide al cerrar el día y llega R pasos después; `IStockpileWater` habla del agua del paso — Consecuencia: montado tal cual, `terraforming.underwater` vería una inundación hasta un día tarde (regla 14) — Propuesta: deuda (disparador: historia que monte `terraforming.underwater`, 020b).
2. `GridNearestFreeCell` recorre toda la rejilla por cada acopio automático nuevo — Consecuencia: posible pico en el paso que aplica un desmonte en un mapa grande — Propuesta: medir con SimCli en 020b; lo sustituye el índice de ADR-0015.

## Notas de cierre
**Cerrada**: 2026-12-17 (cierre en lote) · **Evidencias**: 2026-12-17-bateria-b.md (commit 847f69fc), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote 2026-12-17 (bateria-b PASS). Decisiones propias confirmadas por el usuario: CA-3 de 019p fija las tres tablas de caminos; claves nuevas en data/ sin subir schema_version.

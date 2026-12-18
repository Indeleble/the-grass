# Historia 041: Leer la huella y las cotas objetivo del encargo de un camino

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Hecha (2026-12-18)
> **Capa**: Funcionalidad
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: sesion/r254-terraformacion-041
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-17

## Contexto
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), reglas 9 y 11; `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobado), regla 6
**Pruebas**: criterios de abajo
**Requisitos**: TR-terra-002, TR-cam-008
**ADR**: ADR-0016 (aprobado), D8; ADR-0003 (aprobado); ADR-0029 — raíz de composición (aprobado)
**Resumen del ADR**: caminos pide y lee sus encargos por el puerto de terraformación; ningún sistema lee las columnas privadas de otro.
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Hueco** (entra con la épica congelada como hueco con test): [montaje 019a-2](../montaje/historia-019a-2-comandos-y-huellas-de-caminos-en-la-raiz.md) tiene que implementar `IRoadFootprintReader` sobre la red y necesita la huella y las cotas objetivo del encargo de cada tramo.
**Comprobado en el código (2026-12-17, `main` en 58697189)**:
- La huella del encargo está en `WorkOrders._footprints`, privado; se guarda ya (`WorkOrders.Saving.cs`).
- Las cotas objetivo están en los tramos: `Segments.Of(order)` y `Segments.CellsOf(segment)` dan `TargetCell`. Un tramo `Emptying` lleva la superficie actual y uno `Wall` o `Demolition`, la coronación: no son cotas objetivo del terreno.
- `IRoadWorkOrderReader` solo expone `TryGetState`. Su única implementación en `src/` es `RoadWorkOrders`; hay dobles de `IRoadWorkOrders` en `BuildRoadTests`, `EditRoadTests` y `RoadWorkTests`.
**Reglas del manifiesto (esta capa)**:
- Obligatorio: listas en orden creciente de celda.
- Prohibido: estado nuevo; exponer `WorkOrders` o `Segments` a caminos.

## Criterios de aceptación
- [x] CA-T041-1 (se escribe primero): GIVEN un encargo de camino creado con `IRoadWorkOrders.Create` que corta unas celdas y rellena otras WHEN se lee por `IRoadWorkOrderReader` THEN devuelve la huella completa del encargo, taludes incluidos, en orden creciente de celda y sin repetidos. — `AnOrderThatCutsAndFills_GivesItsWholeFootprintBattersIncluded`, `ACellHeldTwice_GivesItOnceAndInAscendingOrder`
- [x] CA-T041-2: del mismo encargo devuelve la cota objetivo de cada celda que cambian sus tramos `Cut` y `Fill` que no son de cierre, en orden creciente de celda y con una entrada por celda; si una celda está en varios, manda el de identificador mayor. — `CutsAndFills_GiveTheTargetOfEachCellInAscendingOrder`, `ACellInSeveralSegments_TakesTheOneWithTheHigherId`, `TheSegmentsOfAnotherOrder_GiveNothing`
- [x] CA-T041-3: un tramo `Emptying` o `Wall` del encargo no aporta cotas, y un tramo de cierre tampoco. — `ASegmentThatIsNeitherCutNorFill_GivesNoLevels`, `AClosingSegment_GivesNoLevels`
- [x] CA-T041-4: un encargo que no existe devuelve `false`. Uno sin tramos (nada que mover) devuelve `true` con su huella y sin cotas. — `AnOrderThatDoesNotExist_IsFalse`, `AnOrderWithoutSegments_GivesItsFootprintAndNoLevels`
- [x] CA-T041-5: tras exportar e importar `WorkOrders`, la lectura da lo mismo, elemento a elemento. Leer no cambia el hash de `WorkOrders`. — `AfterASaveAndALoad_GivesTheSame`, `Reading_DoesNotChangeTheHash`

## Hash montado
No lo cambia: solo añade una lectura sobre estado que ya existe. El soak solo se compara.

## Notas de implementación
- `[PREGUNTA: aplicada la recomendada — el lector es un método más de IRoadWorkOrderReader (TryGetFootprint, con un record de huella y cotas), que es el puerto que caminos ya recibe; la alternativa es una interfaz nueva, que obliga a la raíz a pasar otro puerto]`. Los dobles de `IRoadWorkOrders` de los tests ganan el método.
- `[PREGUNTA: aplicada la recomendada — la franja bajo el ancho del camino y sus nodos no salen de aquí: los deriva caminos de la red (RoadPlanSurface); terraformación da solo lo que es del encargo]`.

## Fuera de alcance
- Implementar `IRoadFootprintReader` y montarlo (montaje 019a-2). Cambiar lo que se guarda o se hashea. Encargos que no son de un camino.

## Archivos (2 de producción)
- src/Simulation/World/Terraforming/RoadWorkOrders.cs
- src/Simulation/World/Terraforming/WorkOrders.Roads.cs
- tests/Simulation.Tests/World/Terraforming/RoadWorkOrderFootprintTests.cs (nuevo)
- tests/Simulation.Tests/Roads/BuildRoadTests.cs, EditRoadTests.cs y RoadWorkTests.cs (el método nuevo en sus dobles)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~RoadWorkOrderFootprintTests"`, con `TryGetFootprint` devolviendo `true` y un resultado vacío. 16 fallan de 16, todos por aserción:
```
TryGetFootprint_AnOrderThatCutsAndFills_GivesItsWholeFootprintBattersIncluded
  Assert.Equal() Failure: Collections differ
  Expected: CellIndex[] [CellIndex { Value = 520 }, CellIndex { Value = 521 }, ···]
  Actual:   ImmutableArray<CellIndex> []
TryGetFootprint_Reading_DoesNotChangeTheHash
  Assert.Equal() Failure: Collections differ
  Expected: [TargetCell { Cell = CellIndex { Value = 4 }, Target = Elevation { Units = 100 } }]
  Actual:   []
TryGetFootprint_AnOrderThatDoesNotExist_IsFalse
  Assert.False() Failure
  Expected: False
  Actual:   True
Con error: 16, Superado: 0, Omitido: 0, Total: 16
```
**Verde final** (lo rellena /dev-story): sobre `58736018`, 2026-12-17.
- `dotnet build TheGrass.sln`: 0 advertencias, 0 errores. `dotnet format TheGrass.sln --verify-no-changes`: sin cambios.
- `dotnet test TheGrass.sln --no-build --filter "Category!=Slow"`: 8484 de Simulation y 1481 de Presentation, 0 fallan.
- `dotnet test tests/Simulation.Tests --no-build --filter "Category=Slow&FullyQualifiedName~Terraforming"`: 12 pasan; con `~Roads`: 3 pasan.
- SimCli, semilla 1: `hash day=1 time=12:00 step=360 total=4adbe9a3cfd22e95`, igual que en `main`; parado tras ese punto, sin soak.

## Revisión de código
Fecha: 2026-12-17 · Veredicto: APPROVED · Archivos: `RoadWorkOrders.cs`, `WorkOrders.Roads.cs` y sus tests
Filtro previo: `tools/comprobar-premisas.ps1` sin hallazgos y batería rápida en verde. Una pasada, sin cambios obligatorios ni sugerencias.

## Dependencias
- Depende de: ninguna sin hacer (014a-1, 014a-3 y 014c hechas; 022a implementada). No comparte archivos de producción con la [040](historia-040-hash-de-encargos-con-ids-estables.md).
- Desbloquea: [montaje 019a-2](../montaje/historia-019a-2-comandos-y-huellas-de-caminos-en-la-raiz.md).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (No debe cambiar el hash: solo se compara.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-18 (cierre en lote) · **Evidencias**: 2026-12-18-bateria.md (commit 346b2e8a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote 2026-12-18 por orden del usuario (Cierra todo); bateria 2026-12-18 PASS

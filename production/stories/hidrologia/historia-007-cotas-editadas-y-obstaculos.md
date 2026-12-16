# Historia 007: Cotas editadas y obstáculos

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r47-hidrologia
> **Versión del manifiesto**: 2026-12-12b (implementada con 2026-12-08b)
> **Última actualización**: 2026-12-12

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Water/`).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), regla 15
**Pruebas**: `pruebas.md` (en borrador), CA-19a, CA-19b, CA-19c, CA-19h, CA-19i
**Requisitos**: TR-agua-011
**ADR**: ADR-0001 — Método del agua (aprobado), D3; ADR-0008 — Rejilla del terreno (aprobado), D6, D7
**Resumen del ADR**: el solver solo conoce la cota efectiva de la celda; cambia en la fase 1 y el agua responde desde la fase 2 de ese mismo paso (CA-19b).
**Versión del ADR**: 2026-11-29
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: una entrada por celda, en orden de índice.
- Prohibido: obstáculos como muro infinito; recalcular el mapa entero al editar.
- Límite: ≤ 0,1 ms de GPU con 10.000 celdas (S-5); aquí, coste proporcional a las celdas editadas.

## Criterios de aceptación
- [x] De las celdas cambiadas de la rejilla salen las `ElevationEdits` con la cota efectiva (`ITerrainReader.Effective`), ordenadas y sin repetidas (CA-19a: dos órdenes de llegada, mismo estado).
- [x] CA-19b: el paso de agua que sigue a la fase 1 ya usa la cota nueva.
- [x] CA-19c: subir una celda con agua no la pierde. En el cambio de cota el agua se queda en la celda y la lámina de las demás no cambia; en los pasos siguientes sale por sus caras hasta quedar seca en reposo, y el volumen se conserva.
- [x] CA-19h: ningún cambio de cota se rechaza por el agua que haya.
- [x] CA-19i: levantar un muro en una celda con agua no la pierde: el agua se queda en la celda del muro, sale por sus caras y el volumen se conserva.

## Notas de implementación
- CA-19c (decisión del usuario, 2026-12-12, D1; especificación y `agua-nucleo.md` §7 coinciden): el agua desplazada se queda en la celda y sale por las caras en los subpasos siguientes. El test comprueba el volumen y que al reposar la celda rellenada queda seca.
- CA-19i (decisión del usuario, 2026-12-12, D6; `production/informes/cambios-de-diseno/impacto-2026-12-12-muro-con-agua.md`): el muro es el mismo mecanismo de cota editada que el relleno de CA-19c; mismo test con la cota del muro.
- Comprobado en el código (2026-12-12): `CpuWaterSolver` rechaza hoy `ElevationEdits` (`ThrowIfNotSupported`) y fija la cota en el constructor.

## Fuera de alcance
- Los edificios que suben la cota (construcción) y las pasarelas (caminos).

## Archivos
- src/Simulation/Water/WaterElevationEdits.cs
- src/Simulation/Water/CpuWaterSolver.cs
- src/Simulation/Water/WaterSources.cs
- src/Simulation/Water/ChunkCells.cs (refactor)
- src/Simulation/Water/WaterChunkSummarizer.cs (refactor)
- tests/Simulation.Tests/Water/WaterElevationEditsTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~WaterElevationEditsTests"` — 7 con error, 0 superados.
```
ChangedCells_BecomeEditsWithTheEffectiveBed_InCellOrderAndOnce   System.NotImplementedException (WaterElevationEdits.From)
TwoOrdersOfArrival_GiveTheSameWater                              System.NotImplementedException
TheStepThatBringsTheEdit_AlreadyUsesTheNewBed                    System.NotImplementedException
RaisingAWetCell_KeepsItsWaterAndLeavesTheOtherSheetsAlone        System.NotImplementedException
RaisedCell_DrainsThroughItsFacesUntilDryAndNoWaterIsLost         System.NotImplementedException
NoEdit_IsRejectedForTheWaterThereIs                              System.NotImplementedException
EditBeyondTheMap_IsRejected                                      Expected ArgumentOutOfRangeException, Actual NotSupportedException ("The twin does not take elevation edits or rain yet.")
```
**Verde final** (lo rellena /dev-story): `dotnet build` sin warnings y `dotnet format --verify-no-changes` OK. `dotnet test TheGrass.sln`: Presentation 1119/1119; Simulation 7022/7023. El único fallo fue `KeyedRandomStatisticsTests.Run_WholeBattery_FitsTheTimeBudget` (34 s, presupuesto de tiempo, con otras sesiones en marcha); repetido aislado, pasa.

**Cobertura**: CA-19a `TwoOrdersOfArrival_GiveTheSameWater` y `ChangedCells_BecomeEditsWithTheEffectiveBed_InCellOrderAndOnce`; CA-19b `TheStepThatBringsTheEdit_AlreadyUsesTheNewBed`; CA-19c y CA-19i `RaisingAWetCell_…` y `RaisedCell_DrainsThroughItsFacesUntilDryAndNoWaterIsLost`; CA-19h `NoEdit_IsRejectedForTheWaterThereIs`.

**Decisiones propias**
- «Seca en reposo» = 4 unidades (0,1 mm) o menos: es la lámina mínima, por debajo no hay movimiento.
- La gemela guarda la cota editada y `Load` no la toca: quien cargue debe crear el solver con la cota efectiva vigente.
- Los trozos de las celdas editadas se activan en el subpaso 0, como los de las entradas.
- Los tests usan 200 subpasos fijos; con 40 la lámina de 1 m oscilaba (corregido en un segundo commit de test).

**Pendiente, fuera de esta historia**
- Nadie llama todavía a `WaterElevationEdits.From` en el paso del mundo (historia 015).
- Máximo de `activation_period_substeps` de 64 a 16: no hecho; su test (`tests/Simulation.Tests/Content/WaterCoreDataTests.cs`) lo tiene reclamado r46-partida.

## Revisión de código
Fecha: 2026-12-12 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: WaterElevationEdits, CpuWaterSolver, WaterSources, ChunkCells, WaterChunkSummarizer (la hizo la misma sesión)
1. `CpuWaterSolver` queda en 347 líneas (umbral ~300) tras sacar el resumen — Consecuencia: cuesta más leerlo y crecerá con la lluvia — Propuesta: deuda (disparador: historia 014; sacar el movimiento por caras, `MoveFaces` a `NeighbourFlow`).
2. `Load` no restablece la cota: depende de que el solver se cree con la cota vigente — Consecuencia: reutilizar un solver al cargar otra partida usaría la cota anterior — Propuesta: deuda (disparador: historia 016, guardado del agua).

## Dependencias
- Depende de: production/stories/hidrologia/historia-004-gemela-nucleo-de-superficie.md; production/stories/rejilla-del-terreno/historia-006-cambios-del-paso.md; production/stories/rejilla-del-terreno/historia-007-cota-efectiva.md
- Desbloquea: historia 013 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)

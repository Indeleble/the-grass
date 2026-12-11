# Historia 005: Sitios, lotes y mezcla exacta

> **Épica**: recursos-y-materiales (`production/epics/recursos-y-materiales.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: L
> **Rama**: sesion/r1-recursos
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: 2026-12-11

## Contexto
**Especificación**: `docs/10-sistemas/produccion/recursos-y-materiales/especificacion.md` (estado: aprobado), reglas 3 y 4; F1; Casos límite
**Pruebas**: `docs/10-sistemas/produccion/recursos-y-materiales/pruebas.md`, CA-06, CA-07, CA-07b, CA-08, CA-08b, CA-08c, CA-09
**Requisitos**: TR-recur-002
**ADR**: ADR-0004 — Números exactos (D3, aprobado); ADR-0006 (aprobado); ADR-0012 (D1, aprobado)
**Resumen del ADR**: cantidades `long` en unidad mínima y Σ q·a en `Int128`; reparto con resto explícito; tablas propias en orden de id.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: recursos es el dueño único de las cantidades; `IHashableState` e `ISavableState` con test en la primera historia con estado (esta).
- Prohibido: acumular en `double`; recorrer `Dictionary` de entidades; reutilizar ids.
- Límite: —

## Criterios de aceptación
- [x] CA-06: 10 000 sumas y restas de 0,1 m³ dejan exactamente 0; 0,1 + 0,2 = 0,3. — `Deposit_ThousandsOfTenths_ThenWithdrawn_LeavesExactlyNothing`, `Deposit_OneTenthAndTwoTenths_MakeExactlyThreeTenths`
- [x] CA-07 y CA-07b: lotes por variante discreta; en almacenamiento y montón se juntan; en tránsito y obra, no; sitios distintos no se juntan. — `Deposit_SameVariantInAStorageOrAPile_JoinsTheLot`, `Deposit_SameVariantInDifferentSites_KeepsOneLotInEach`
- [x] CA-08, CA-08b, CA-08c: mezcla ponderada con Σ q·a exacto (valor 1/3 como `Ratio`). — `Deposit_ContinuousAttribute_IsAveragedByQuantity`, `Deposit_AverageThatIsNotATerminatingDecimal_IsKeptExactly`, `Deposit_EarthWithSoil_AveragesBothAttributes_AndEarthWithoutCarriesNone`
- [x] CA-09: un lote a 0 desaparece sin excepción. — `TryWithdraw_TheWholeLot_RemovesItAndKeepsTheStorage`, `TryWithdraw_TheWholeOfAPile_RemovesThePile`
- [x] CA-REC005-5: exportar → importar → mismo hash; una cantidad que desbordaría lanza `OverflowException` sin cambiar nada. — `ExportThenImport_…`, `ImportThenExport_WithMoreContentThanWhenSaved_…`, `Deposit_QuantityThatWouldOverflow_ThrowsAndChangesNothing`
- [x] Determinismo: sitios y lotes en orden estable. — `LotsOf_IsTheSameWhateverTheOrderOfTheDeposits`, `WriteState_SameOperationsTwice_GivesTheSameBytes`
- [x] Rendimiento: sin índices a escala (ADR-0015). — listas ordenadas con búsqueda binaria, sin índices

## Notas de implementación
- Tipos de cantidad de la épica de números; lista de IDs de texto al exportar.
- Las escrituras de esta historia son internas; los comandos con tipo y dueño llegan en la 006.

## Fuera de alcance
- Existencias (007), reservas (008), traspasos (009).

## Archivos
- src/Simulation/Resources/ResourceSites.cs
- src/Simulation/Resources/Lot.cs
- src/Simulation/Resources/ResourceState.cs
- tests/Simulation.Tests/Resources/LotMixingTests.cs
- tests/Simulation.Tests/Resources/ResourceStateRoundTripTests.cs
- tests/Simulation.Tests/Resources/ResourceFixtures.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Recursos/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~Tests.Resources.LotMixingTests|FullyQualifiedName~Tests.Resources.ResourceStateRoundTripTests"` con solo las firmas: todos los tests nuevos fallan con `System.NotImplementedException : The method or operation is not implemented.` (p. ej. `LotMixingTests.Deposit_OneTenthAndTwoTenths_MakeExactlyThreeTenths`, `ResourceStateRoundTripTests.ExportThenImport_GivesTheSameBytes_AndKeepsTheNextId`).
**Verde final** (lo rellena /dev-story): `dotnet build TheGrass.sln` sin warnings, `dotnet format --verify-no-changes` limpio. `dotnet test TheGrass.sln`: 627 (Presentation) + 5348 (Simulation) tests, con un único fallo (`System.HashCode` prohibido en `LotVariant`), corregido y repetido en verde junto con los tests de `Resources` y de arquitectura. Soak aplazado (no existe SimCli).

Commits: test `727edaed` → feat `b2171064` → refactor `9ce84729`.

**Decisiones propias**:
- [PREGUNTA: aplicada la recomendada] Dentro de una misma carga u obra hay un solo lote por variante, como en almacenamiento y montón; «no juntan sus lotes con los de otras» se cumple porque cada carga y cada obra es un sitio propio.
- [PREGUNTA: aplicada la recomendada] Los atributos continuos son opcionales por lote (la tierra sin suelo no los lleva) y un lote con ellos no se junta con uno sin ellos. La regla «solo con suelo» queda para la validación de `data/`.
- [PREGUNTA: aplicada la recomendada] El valor de un atributo continuo se guarda en milésimas enteras (`Lot.ValueScale`), valor técnico de la representación.
- Al partir un lote, el resto de Σ q·a se queda en lo que no se saca.
- Un montón vacío se borra; un almacenamiento, una carga o una obra vacíos se quedan.

## Revisión de código
Fecha: 2026-12-11 · Autorrevisión (misma sesión) · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `Lot.cs`, `ResourceSites.cs`, `ResourceState.cs`
1. Las cargas y las obras vacías no se borran y no hay forma de retirar un sitio — Consecuencia: la lista de sitios crece con cada viaje — Propuesta: deuda (disparador: historia 009, traspasos).
2. `ResourceState.WriteState` copia todos los sitios y lotes antes de escribir — Consecuencia: asignaciones en cada hash — Propuesta: deuda (disparador: primera medida de hash con SimCli).
3. `Lot.ValueOf`/`SumOf`/`Carries` buscan el atributo por texto — Consecuencia: ninguna mientras nadie lo lea en un bucle del paso — Propuesta: deuda (disparador: primer consumidor que lea atributos cada paso).

## Dependencias
- Depende de: production/stories/recursos-y-materiales/historia-001-definicion-tipada-del-catalogo.md; production/stories/numeros-exactos/historia-002-cantidades-por-magnitud.md; production/stories/guardado-y-carga/historia-002-contrato-isavablestate.md; épicas bucle-y-hash y entidades
- Desbloquea: historias 006 a 012 y 015

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-11 · **Criterios**: 7 de 7 · **Desviaciones**: soak aplazado (no existe SimCli) · **Evidencias**: `LotMixingTests`, `ResourceStateRoundTripTests`; test `727edaed` antes que feat `b2171064`, refactor aparte `9ce84729`; al cerrar, build completo sin warnings y `dotnet format --verify-no-changes` limpio; batería no repetida (última pasada tras integrar la ronda 1: 5687 de Simulation y 641 de Presentation en verde)
**Revisión**: autorrevisión de la sesión que implementó (sin contexto limpio), APPROVED WITH SUGGESTIONS · **Captura revisada por**: N/A
**Veredicto**: COMPLETE WITH NOTES · **Deuda**: TD-374, TD-375, TD-376

## Decisiones fuera del diseño
- Las de «Decisiones propias», con su marca `[PREGUNTA: aplicada la recomendada]`: pendientes de que el usuario las confirme; no bloquean.

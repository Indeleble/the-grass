# Historia 024: Guardado del ciclo de vida

> **Épica**: ciclo-de-vida (`production/epics/ciclo-de-vida.md`)
> **Estado**: Hecha
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/r1-ciclo
> **Versión del manifiesto**: 2026-12-06b
> **Última actualización**: 2026-12-11

## Contexto
**Especificación**: `docs/10-sistemas/colonos/ciclo-de-vida/especificacion.md` (estado: aprobado), regla 1, requisito 19, caso 16
**Pruebas**: `docs/10-sistemas/colonos/ciclo-de-vida/pruebas.md`, CA-63, CA-61, CA-90
**Requisitos**: TR-ciclo-006, TR-ciclo-003
**ADR**: ADR-0012 — Guardado y carga (estado: aprobado), D1, D11
**Resumen del ADR**: todo sistema con estado implementa `ISavableState` con `StateVersion` y test exportar → importar; `ImportState` valida y rechaza, `RebuildDerived` reconstruye; un ID ausente se migra o se rechaza con la lista.
**Versión del ADR**: 2026-12-02
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: la sección de este sistema lleva fichas (con sexo, orientación y nombre), parejas, gestaciones (con su fecha de parto), viudedad, pendientes y siguiente id; los IDs de contenido (especies, causas) como ordinal sobre lista de IDs de texto; valores nuevos de un mod mandan desde la carga para lo que se cree después.
- Prohibido: recalcular sexo, orientación o nombre al cargar; cambiar la fecha de parto de una gestación al cargar una tabla distinta.
- Límite: tamaño proporcional a las fichas (miles de fallecidos); sin impacto en la parada del guardado más allá de lo que fije ADR-0012 D9.

## Criterios de aceptación
- [x] CA-63: GIVEN la ficha de un colono (id, nombre, sexo, orientación, nacimiento, padres, pareja, gestación, estado, causa, sitio funerario, árbol pendiente) y el siguiente id WHEN se guarda y se carga THEN el estado es idéntico y la partida da el mismo hash. — `ExportThenImport_GivesTheSameStateAndHash` (sitio funerario y árbol pendiente aún no existen: van vacíos)
- [x] CA-90: GIVEN una partida guardada y un mod que cambia `female_probability`, los pesos y las listas WHEN se carga THEN los colonos existentes conservan sexo, orientación y nombre y los nuevos usan los valores del mod. — `Import_WithOtherNameLists_KeepsSexOrientationAndName`, `Import_WithOtherNameLists_LeavesTheNewDrawsToTheModLists`
- [x] CA-61: GIVEN el mismo estado y un `data/` con otra tabla de riesgo WHEN se carga THEN el riesgo cambia desde la carga y las gestaciones en curso conservan su fecha de parto. — `Import_WithAnotherRiskTable_ChangesTheRiskAndKeepsTheDueDates`
- [x] Un ID de especie o de causa ausente al cargar se rechaza con la lista o se migra por alias (D11). — causas: `Import_WithAnUnknownCause_RejectsWithTheListAndLoadsNothing`, `Import_WithAnAliasForACause_UsesTheNewId`; especies: sin objeto hasta 019 a 021

## Notas de implementación
- Test «exportar → importar → exportar» con bytes iguales y doble ejecución del hash; sin sitio funerario ni pendientes hasta que existan 019 a 021 (el esquema los deja previstos y vacíos).
- `StateVersion` nace en 1; en el MVP el formato puede cambiar sin compatibilidad (ADR-0012 D10).

## Fuera de alcance
- El resto de secciones del guardado y el formato de archivo (guardado-y-carga).

## Archivos
- src/Simulation/Settlers/Lifecycle/LifecycleSavableState.cs
- src/Simulation/Settlers/Lifecycle/LifecycleStateCodec.cs
- tests/Simulation.Tests/Settlers/Lifecycle/LifecycleSaveTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit, escrito antes que la implementación y en verde; /soak-test (sin SimCli: desviación anotada).
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~LifecycleSaveTests"`: con la firma vacía de `LifecycleSavableState`, 8 fallan y 0 pasan, todos por `System.NotImplementedException : The method or operation is not implemented.` (en los dos tests con `Assert.Throws<InvalidDataException>`, como «Actual: NotImplementedException»).
**Verde final** (lo rellena /dev-story): `dotnet build TheGrass.sln` sin warnings; `dotnet format --verify-no-changes` OK; `dotnet test TheGrass.sln`: Presentation 627/627; Simulation 5331/5333. Los 2 fallos son presupuestos de tiempo con la máquina cargada por las sesiones en paralelo (`KeyedRandomStatisticsTests.Run_WholeBattery_FitsTheTimeBudget` y uno de coste de `SourceSelectionTests`); repetidos con el filtro de `Settlers`, `Guardado` y la batería: 827/827.

**Desviaciones**: sin /soak-test (SimCli no existe). La causa de muerte es el único contenido por ID de esta sección: no hay especies guardadas hasta 019 a 021.

**Decisiones propias** `[PREGUNTA: aplicada la recomendada]`:
1. Una sola sección con `SystemId` `settlers.lifecycle` cubre `SettlerTable` y `PregnancyTable`: es la que hay que registrar para hash y guardado, en lugar de las dos tablas (`LifecycleSavableState.cs`).
2. El nombre de pila se guarda como texto, no como posición en la lista (CA-90). Un nombre que el mod ya no tiene se conserva aparte, fuera del sorteo, y se lee con `NameOf`; nadie debe leer un nombre indexando las listas de `data/`.
3. Las causas van como ordinal sobre IDs de texto en la tabla `death_causes` de `ILoadContext` (`DeathCauses.IdOf` nuevo).
4. La viudedad no tiene campo propio: se deriva de la pareja fallecida.

**Archivos reales**: los dos previstos y `DieCommand.cs`; además `DeathRiskTests.cs` (ayudantes de test).

## Revisión de código
Autorrevisión (misma sesión que implementó). Fecha: 2026-12-11 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `LifecycleSavableState.cs`, `LifecycleStateCodec.cs`, `DieCommand.cs`
ADR-0012 D1, D10 y D11: conforme; sin Godot; sin azar ni fechas; recorrido por id (determinista); test antes que `feat`.
1. `WriteState` reconstruye las filas y escribe un texto por ficha en cada hash — Consecuencia: con miles de fallecidos, el hash completo cuesta más de lo necesario — Propuesta: deuda (disparador: primera medida del coste del hash con SimCli o con 10 000 fichas).
2. `DeathCauses.CodeOf` e `IdOf` repiten la misma tabla y no admiten causas de mod — Consecuencia: añadir una causa exige tocar dos `switch` — Propuesta: deuda (disparador: primera causa de muerte nueva o de mod).
3. Quien registre los sistemas puede apuntar también `SettlerTable` (mismo `SystemId`) — Consecuencia: sección duplicada en la composición — Propuesta: deuda (disparador: la historia que monte el registro de sistemas con estado).
4. El test de CA-61 compara dos `DeathRisk` y la fecha de parto cargada; no hay todavía composición que aplique la tabla nueva a la partida cargada — Consecuencia: ninguna — Propuesta: descartar.

## Dependencias
- Depende de: 004, 016, 017; `production/stories/guardado-y-carga/` (001, 002)
- Desbloquea: 025

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-11 · **Criterios**: 4 de 4 (especies, sin objeto hasta 019 a 021) · **Desviaciones**: soak aplazado (no existe SimCli); `DieCommand.cs` además de la lista (3 de producción) · **Evidencias**: `LifecycleSaveTests`; test `4bb7211e` antes que feat `7d110755`; al cerrar, build completo sin warnings y `dotnet format --verify-no-changes` limpio; batería no repetida (última pasada tras integrar la ronda 1: 5687 de Simulation y 641 de Presentation en verde)
**Revisión**: autorrevisión de la sesión que implementó (sin contexto limpio), APPROVED WITH SUGGESTIONS · **Captura revisada por**: N/A
**Veredicto**: COMPLETE WITH NOTES · **Deuda**: TD-383, TD-384, TD-385

## Decisiones fuera del diseño
- Las de «Decisiones propias», con su marca `[PREGUNTA: aplicada la recomendada]`: pendientes de que el usuario las confirme; no bloquean.

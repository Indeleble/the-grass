# Historia 004: Ficha del colono, tabla y hash

> **Épica**: ciclo-de-vida (`production/epics/ciclo-de-vida.md`)
> **Estado**: Hecha
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/dev-ciclo-004
> **Versión del manifiesto**: 2026-12-06b
> **Última actualización**: 2026-12-06

## Contexto
**Especificación**: `docs/10-sistemas/colonos/ciclo-de-vida/especificacion.md` (estado: aprobado), reglas 1 y 2, estados «Colono (vital)»
**Pruebas**: `docs/10-sistemas/colonos/ciclo-de-vida/pruebas.md`, CA-17 (estado), CA-83 (identidad estable), CA-64
**Requisitos**: TR-ciclo-003
**ADR**: ADR-0006 — Entidades (estado: aprobado); ADR-0002 D11 (estado: aprobado)
**Resumen del ADR**: tablas propias con columna `Id` estrictamente creciente y contador exportable; el id no se reutiliza; todo sistema con estado implementa `IHashableState` con test de doble ejecución.
**Versión del ADR**: ADR-0006 2026-12-01 · ADR-0002 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: tabla propia con ids `long` (también en las interfaces entre sistemas); bajas marcadas y compactadas en orden; `IHashableState` en la primera historia; el colono Fallecido **no** se da de baja (la ficha se conserva siempre).
- Prohibido: `Dictionary` o `GetHashCode` en caminos que afecten al resultado; reutilizar un id; referenciar Godot, `DateTime` o `Random` globales (CA-64).
- Límite: cientos de vivos y miles de fallecidos tras siglos (casos límite 21); memoria lineal.

## Criterios de aceptación
- [x] CA-83 (identidad; `Add_InOrder_IssuesIncreasingIdsFromOne`, `MarkDeceased_ThenAdd_KeepsTheIdAndNeverReusesIt`, `Add_TwoSettlersWithTheSameName_AreToldApartById`): GIVEN colonos creados en orden WHEN uno muere THEN conserva su id, que no cambia ni se reutiliza para otro, y el siguiente colono recibe el siguiente entero libre; dos colonos con el mismo nombre se distinguen por el id.
- [x] CA-17 (estado; `Get_AfterMarkDeceased_KeepsTheWholeSheetAndRecordsTheDeath`, `MarkDeceased_ARow_NoLongerCountsAsAlive`, `ChildrenOf_ADeceasedParent_StillListsTheChildrenInIdOrder`): GIVEN un Fallecido WHEN se consulta THEN su ficha conserva nombre, sexo, orientación, `contador_nacimiento`, padres, pareja (congelada), fecha, edad y causa de muerte; no cuenta como Vivo; sus padres e hijos (derivados de los padres de los demás) siguen consultables.
- [x] Hash (`Hash_TwoRunsWithTheSameInputs_Match`, `Hash_ADifferentField_ChangesTheHash`, `Hash_TheIdCounter_EntersTheState`): GIVEN dos ejecuciones con las mismas entradas WHEN se calcula el hash de este sistema THEN coincide; cambiar sexo, orientación o nombre de una ficha cambia el hash (entran en él).
- [x] CA-64 (`ForbiddenClockAndRandomTests` y el resto de `Architecture/`, en verde con el código nuevo): el test de arquitectura existente cubre el código nuevo: sin Godot, `DateTime` ni `Random` globales.

## Notas de implementación
- La ficha: id, sexo, orientación, nombre, `contador_nacimiento` (en días naturales, con el tipo de ADR-0004; puede ser negativo), madre, padre, pareja, estado vital, fecha, edad y causa de muerte, y sitio funerario (su relleno es de 019/021). Los hijos no se guardan.
- Las columnas de sexo y orientación son enteros (listas cerradas); el nombre, un índice en la lista de `data/` más la cadena si ADR-0006 lo exige; lo decide /dev-story con el ADR.
- Sin archivado de fallecidos en esta versión (caso 21): se anota si el soak (026) lo pide.
- Procesos y orden: este sistema no tiene proceso por paso; el paso diario se registra en las historias 010, 013, 015 y 016 en el orden de TR-ciclo-005.

## Fuera de alcance
- Historias 005 y 006: sortear los tres campos y calcular la edad. Historia 009: la muerte. Historia 024: guardar.

## Archivos
- src/Simulation/Settlers/Lifecycle/SettlerTable.cs
- src/Simulation/Settlers/Lifecycle/SettlerRecord.cs
- src/Simulation/Settlers/Lifecycle/LifecycleState.cs
- tests/Simulation.Tests/Settlers/Lifecycle/SettlerTableTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Settlers/Lifecycle/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~SettlerTableTests"` — los 13 tests de `SettlerTableTests` fallan (CA-83, CA-17, hash) con `System.NotImplementedException : The method or operation is not implemented.` en `SettlerTable.Add` (firmas sin comportamiento). `Con error! - Con error: 13, Superado: 0, Total: 13`.
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` — Simulation.Tests 2760 pasan, 0 fallan; Presentation.Tests 55 pasan · `dotnet build` 0 warnings · `dotnet format --verify-no-changes` OK. Commits: test f0103b3 → feat d2a2264.
**Soak**: NOT ASSESSED — no existe SimCli (desviación permitida hasta que exista).

## Dependencias
- Depende de: 003; `production/stories/entidades/` (001 a 004), `production/stories/bucle-y-hash/historia-001-escritor-canonico-y-hash.md`
- Desbloquea: 005 a 026

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Aplazado: sin SimCli.)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [x] /revisar-codigo aprobado (con sugerencias).

## Revisión de código
Fecha: 2026-12-06 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: SettlerTable.cs, SettlerRecord.cs, LifecycleState.cs, SettlerTableTests.cs
1. `AliveCount` es un contador derivado que ningún camino de carga reconstruye — Consecuencia: la historia 024 (guardado) cargará una tabla con `AliveCount` incorrecto si no lo recalcula — Propuesta: deuda (disparador: historia 024)
2. `SetPartner`, `MarkDeceased` y `Get` lanzan con un id desconocido y `MarkDeceased` con un Fallecido, sin test — Consecuencia: un cambio futuro puede romper esos errores sin aviso — Propuesta: deuda (disparador: historia 009, que fija el rechazo de `morir`)
3. Madre, padre y pareja no se validan (ids inexistentes, la propia ficha) — Consecuencia: un llamador erróneo guarda referencias colgantes que luego leen 013 y 017 — Propuesta: deuda (disparador: historia 013)
4. `ChildrenOf` reserva una lista por llamada — Consecuencia: coste si se llama por colono y paso (herencia, 017) — Propuesta: deuda (disparador: medición del soak 026)
5. `Death.CauseCode` es un entero sin tabla de causas; el sitio funerario no está en la ficha — Consecuencia: 009 y 019/021 tendrán que añadir la tabla de causas y la columna — Propuesta: descartar (ya previsto por la historia)

## Notas de cierre
**Cerrada**: 2026-12-06 · **Criterios**: 4 de 4 · **Desviaciones**: soak NOT ASSESSED (sin SimCli); no fusionada (sesión en paralelo) · **Evidencias**: 13 tests de `SettlerTableTests`, suite completa en verde
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS · **Captura revisada por**: N/A
## Decisiones fuera del diseño
- El nombre se guarda como `NameRef` (lista Female/Male/Neutral + índice), sin cadena: ADR-0006 admite la cadena solo en tablas pequeñas y no hay columna de texto (`SettlerRecord.cs`) · se queda, 2026-12-06
- Causa de muerte como entero `CauseCode` hasta que 009 defina la tabla de causas (`SettlerRecord.cs`) · se queda, 2026-12-06
- `SystemId` = `settlers.lifecycle` (`SettlerTable.cs`) · se queda, 2026-12-06
- Sin sitio funerario en la ficha: lo añaden 019/021 (`SettlerTable.cs`) · se queda, 2026-12-06

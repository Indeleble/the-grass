# Historia 004: Lista única del juego base en `Content`; SimCli la usa

> **Épica**: montaje (`production/epics/montaje.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: main (sesión admin sin ventana, por indicación del prompt)
> **Sesión**: **admin** (toca `tools/SimCli/Program.cs`)
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-12

## Contexto
**Especificación**: transversal (datos y mods)
**Requisitos**: TR-datos-003, TR-nec-004
**ADR**: ADR-0029 (aprobado), D1 y D10 historia 4; ADR-0007 (aprobado)
**Resumen del ADR**: una única función de `Content` carga y valida `data/` con todos los bindings y validadores del juego base; SimCli y `Game` la llaman y no tienen su propia lista.
**Versión del ADR**: ADR-0029 2026-12-12
**Ensamblado**: Content, tools/SimCli
**APIs de Godot**: Ninguna
**Resuelve**: D1 (lista), M2 (parte: la lista)
**Comprobado en el código (2026-12-12)**: la lista vive en `tools/SimCli/Program.cs:103-129` (`LoadContent`): 5 tablas, 11 parámetros y 2 validadores cruzados, con `ContentLoader(folder, tables, validators, parameters:)`.

## Criterios de aceptación
- [x] CA-MON004-1: `BaseGameContent.Load(dataFolder)` carga la carpeta real sin errores y devuelve el mismo `ContentSet` (mismo hash de `data/`) que la lista de SimCli antes del cambio.
- [x] CA-MON004-2: `tools/SimCli/Program.cs` no contiene ningún binding ni validador; llama a `BaseGameContent.Load`.
- [x] CA-MON004-3: un test recorre `data/` y comprueba que todo archivo de datos tiene binding en la lista (ninguno sobra ni falta), incluido `day_bands` (003).
- [x] CA-MON004-4 (criterio 6 de ADR-0029, parte de SimCli): un horario por defecto que no cae en límites de franja se rechaza con el mismo error al cargar con `BaseGameContent.Load` que al ejecutar SimCli.

Cobertura: CA-1 mismo hash en el test de la implementación (df9a59d1, contra la lista escrita a mano) y en SimCli antes y después; CA-2 `SimCli_Source_HasNoListOfItsOwn`; CA-3 `Load_WithoutAnyOneDataFile_NamesIt` y `DataFolder_LoadedWithItsBindings_HasNoErrors`; CA-4 `Run_ScheduleOffTheDayBands_FailsWithTheErrorOfTheBaseGameList`.

## Notas de implementación
- `[PREGUNTA: aplicada la recomendada: los mods entran como parámetro opcional de `Load` en la historia que los cargue; aquí solo el juego base]`.
- `Game` añade el idioma por su cuenta (D1); no entra en esta lista.

## Fuera de alcance
- La raíz (010a); `Game` (013).

## Archivos
- src/Content/BaseGameContent.cs (nuevo)
- tools/SimCli/Program.cs
- tests/Simulation.Tests/Content/BaseGameContentTests.cs (nuevo)
- tests/Simulation.Tests/Content/DataFolderTests.cs
- tests/Simulation.Tests/Content/DataCopy.cs (nuevo)
- tests/Simulation.Tests/SimCli/SimCliProcessTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde; SimCli `--seed 1 --days 1` da el mismo hash de `data/` antes y después.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~BaseGameContentTests|FullyQualifiedName~SimCliProcessTests"` → `Con error: 4, Superado: 26`: tres por `System.NotImplementedException` (`Load_RealData_*`, `Load_WithoutAnyOneDataFile_NamesIt`, `Run_ScheduleOffTheDayBands_*`) y `SimCli_Source_HasNoListOfItsOwn` por `Assert.Contains() Failure: Sub-string not found`. SimCli antes del cambio, `--seed 1 --days 1`: `data_hash: a7394a86f1727901aa25b2b881b1b81e6fc46cdff54c3ed14e0c3ecda2dec74d`.
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` → Simulation 6841 pasan, 1 omitido, 0 fallan; Presentation 1119 pasan. Build sin warnings y formato correcto. SimCli `--seed 1 --days 1` después: `data_hash: a7394a86f1727901aa25b2b881b1b81e6fc46cdff54c3ed14e0c3ecda2dec74d`, igual que antes.

## Dependencias
- Depende de: 003.
- Desbloquea: 010b, 013.
- En paralelo con: 007, 008a, 015 (es de sesión admin).

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (No cambia la simulación.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [x] /revisar-codigo aprobado.

## Revisión de código
Fecha: 2026-12-12 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: BaseGameContent, SimCli/Program
1. `BaseGameContent.Load` devuelve solo el `ContentSet` (firma de ADR-0029): las franjas, datos de presentación, no salen por ella — Consecuencia: `Game` no podrá leer las franjas con esta llamada — Propuesta: deuda (disparador: historia 013 o la de velocidades; añadir una variante que entregue también `PresentationData` desde la misma lista).
2. El cargador de hidrología u otros datos de sesiones en curso no está en `main` (hoy ninguna añade `data/`) — Consecuencia: un archivo nuevo sin entrada en la lista hace fallar la carga — Propuesta: quien lo integre lo añade a `BaseGameContent`.

## Desviaciones
- Sin rama propia: commits en `main` (sesión admin sin ventana).
- El test de CA-MON004-2 se corrigió en df9a59d1: prohibía también `WorldTimeBinding.Name`, con el que SimCli lee una tabla ya cargada.
- Tras demostrar la equivalencia, `DataFolderTests.LoadBaseGame` llama a `BaseGameContent.Load`.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)

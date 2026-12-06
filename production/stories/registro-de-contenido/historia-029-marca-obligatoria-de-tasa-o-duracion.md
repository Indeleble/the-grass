# Historia 029: Marca obligatoria de tasa o duración

> **Épica**: registro-de-contenido (`production/epics/registro-de-contenido.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/dev-cargador-c
> **Versión del manifiesto**: 2026-12-05
> **Última actualización**: 2026-12-06

## Contexto
**Especificación**: `docs/10-sistemas/partida/inicio-y-fin/especificacion.md` (estado: aprobado), datos inválidos bloquean crear partida
**Pruebas**: criterios de ADR-0007 (unidades) y ADR-0004 D4
**Requisitos**: TR-datos-004
**ADR**: ADR-0007 — Datos y convenciones (estado: aprobado); ADR-0004 (estado: aprobado)
**Resumen del ADR**: la unidad va en el nombre del campo y las cantidades se convierten desde el texto.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Content
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: ningún campo con unidad de tiempo se interpreta sin que el esquema diga qué es.
- Prohibido: deducir del nombre si es tasa o duración.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [x] CA-RC029-1 (decisión 9, 2026-12-05): un campo cuyo nombre termina en una unidad de tiempo declara en su esquema si es duración o tasa; si no lo declara, es un error del esquema. — `Check_TimeFieldWithoutMark_IsAnError`, `Check_WorldTimeFieldWithoutMark_IsAnError`, `Check_NestedTimeFieldWithoutMark_IsAnError`, `Check_TimeFieldWithAMark_Passes`, `Check_FieldThatIsNoAmountOfTime_AsksNoMark`, `Check_TimeFieldMarkedBothWays_IsAnError`
- [x] CA-RC029-2: leer como duración un campo marcado como tasa, o al revés, falla con un motivo claro. — `TryDuration_FieldMarkedAsARate_ThrowsSayingSo`, `TryRate_FieldMarkedAsADuration_ThrowsSayingSo`, `TryDurationAndTryRate_FieldWithoutOneMark_Throw`, `Load_ParameterMarkedAsARate_FailsWhenReadAsADuration`, `Load_ParameterMarkedAsADuration_IsReadAsOne`, `LoadWithMods_EntryAddedByAMod_IsReadWithTheMarksOfTheSchema`
- [x] CA-RC029-3: el esquema de `data/partida/tiempo/` lleva la marca y la carpeta `data/` sigue validando. — `BaseData_WorldStep_IsMarkedAsADuration`, `DataFolder_Schemas_FollowTheUnitConventions`, `DataFolder_LoadedWithItsBindings_HasNoErrors`

## Notas de implementación
- El nombre de la marca no lo fija ningún ADR: aplicar la recomendada y marcar `[PREGUNTA]`. La regla para `.claude/rules/data.md` la escribe la principal.

## Archivos
- src/Content/SchemaConventions.cs
- src/Content/QuantityConverter.cs
- src/Content/ErrorMessages.cs
- src/Content/JsoncDocument.cs
- src/Content/ValidationPipeline.cs
- data/partida/tiempo/tiempo.schema.json
- tests/Simulation.Tests/Datos/ (TimeMarkTests, QuantityConverterTests, SchemaConventionsTests, SchemaReferenceTests)
- tests/Simulation.Tests/Time/WorldTimeDataTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~TimeMarkTests|FullyQualifiedName~DataFolderTests|FullyQualifiedName~BaseData_WorldStep"` → 27 fallan, 16 pasan (casos frontera y `DataFolderTests`). Firmas vacías: `JsoncDocument.DescribeWith` y `QuantityConverter.TryRate` lanzan `NotImplementedException`.
```
Check_TimeFieldWithoutMark_IsAnError(name: "espera_s") [FAIL]  Expected: ["a.schema.json:1 [espera_s] falta «x-flujo» en un c"···]  Actual: []
Check_TimeFieldMarkedBothWays_IsAnError [FAIL]  Expected: 1  Actual: 0
TryDuration_FieldMarkedAsARate_ThrowsSayingSo, Load_ParameterMarkedAsARate_FailsWhenReadAsADuration [FAIL]  Expected: typeof(System.ArgumentException)
BaseData_WorldStep_IsMarkedAsADuration [FAIL]  System.NotImplementedException (JsoncDocument.DescribeWith)
```
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` → 2604 pasan (55 Presentation, 2549 Simulation), 0 fallan · `dotnet build` sin warnings · `dotnet format --verify-no-changes` sin cambios.

## Decisiones propias
- [PREGUNTA: aplicada la recomendada] La marca es `x-flujo`, que ADR-0007 ya define: `true` = tasa, `false` = duración. No se crea una segunda palabra que pueda contradecirla. Una tasa sigue sin poder ser de clase `mundo`.
- [PREGUNTA: aplicada la recomendada] Unidades de tiempo al final del nombre: `_s`, `_h`, `_dia`, `_dias` (también antes de `_mundo`). Fuera: `_min` (se lee como mínimo), `_ms`, estaciones y años.
- [PREGUNTA: aplicada la recomendada] Solo los campos numéricos la exigen; `hora_inicio_h` es un texto «hh:mm».
- [PREGUNTA: aplicada la recomendada] Declarar `true` y `false` para el mismo campo es un error del esquema.
- [PREGUNTA: aplicada la recomendada] La lectura con la marca equivocada, sin ella o sin esquema lanza `ArgumentException`: es un fallo del código o del esquema del juego, no de un archivo de datos.
- [PREGUNTA: aplicada la recomendada] `TryRate` (nuevo) da la razón exacta del número tal como se escribe, sin convertir a la unidad mínima ni admitir «n/d».
- El esquema llega al conversor dentro del documento (`JsoncDocument.DescribeWith`), que pone `ValidationPipeline`; así no cambian los enlaces ni el cargador y la historia cabe en 6 archivos.
- La heurística del nombre que distinguía flujos de duraciones (historia 019) desaparece; la de cocientes sigue para volumen, agua y masa.
- Cambio de esquema en `tiempo.schema.json`: solo una anotación; los datos no cambian y no hace falta migración.

## Desviaciones
- La dependencia 028 no está `Hecha`: encadenada en la misma rama con permiso del usuario (2026-12-05).
- Archivos distintos de los previstos: `JsoncDocument.cs` y `ValidationPipeline.cs` en lugar de `SchemaTree.cs`.
- Soak no aplica: no cambia `Simulation`.
- Revisión de código sin el agente especialista (no hay código de `src/Game`; sesión sin subagentes).

## Dependencias
- Depende de: production/stories/registro-de-contenido/historia-028-referencias-entre-esquemas.md
- Desbloquea: los primeros esquemas con tasas

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [x] Si cambia la simulación: /soak-test con semilla fija sin regresiones. — N/A, no cambia `Simulation`.
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. — N/A.
- [x] /revisar-codigo aprobado. — APPROVED WITH SUGGESTIONS.

## Notas de cierre
**Cerrada**: 2026-12-06 · **Criterios**: 3 de 3 · **Desviaciones**: dependencia 028 cerrada justo antes, en la misma rama (encadenada con permiso del usuario); sin soak (no cambia `Simulation`; `data/partida/tiempo/tiempo.schema.json` solo gana una anotación) · **Evidencias**: `dotnet test TheGrass.sln` 2552 + 55 en verde, `dotnet build` sin warnings, `dotnet format --verify-no-changes` sin cambios; el test (`71e003d`) va antes que la implementación (`95e2e78`) y el refactor (`fd4119c`) aparte
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS · **Captura revisada por**: N/A
## Decisiones fuera del diseño
- Las de «Decisiones propias» (`x-flujo`, unidades `_s/_h/_dia/_dias`, solo numéricos, `ArgumentException`, `TryRate`) · se quedan, 2026-12-06; la regla para `.claude/rules/data.md` la escribe la principal

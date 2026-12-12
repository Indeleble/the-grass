# Historia 003: Franjas horarias en `data/` y su validador

> **Épica**: montaje (`production/epics/montaje.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Datos
> **Estimación**: M
> **Rama**: main (sesión admin sin ventana, por indicación del prompt)
> **Sesión**: **admin** (toca `tools/SimCli/Program.cs`)
> **Versión del manifiesto**: 2026-12-08b (no incluye ADR-0029: regenerar antes de empezar)
> **Última actualización**: 2026-12-12

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (aprobada), regla 6 y validación (línea «Datos rechazados al validar»); `docs/10-sistemas/colonos/necesidades/especificacion.md` (aprobada), horario por defecto
**Requisitos**: TR-nec-004, TR-datos-003
**ADR**: ADR-0029 (aprobado), D8 y D10 historia 3; ADR-0007 (aprobado), punto 11
**Resumen del ADR**: las franjas son datos de presentación en un archivo junto a `time.jsonc`; la regla «sueño y trabajo del horario por defecto caen en límites de franja» pasa a ser un validador cruzado del archivo de franjas, que lee el horario de necesidades; desaparece `timeBandLimitsSeconds`.
**Versión del ADR**: ADR-0029 2026-12-12 · ADR-0007 (vigente)
**Ensamblado**: Content, `data/`, tools/SimCli
**APIs de Godot**: Ninguna
**Resuelve**: A7
**Comprobado en el código (2026-12-12)**: `NeedsDefinitionValidator.Schedule(IReadOnlyList<int> timeBandLimitsSeconds)` (`src/Content/NeedsDefinitionValidator.cs:31`) usa `NeedsScheduleRules(bandLimits)` (`src/Content/NeedsScheduleRules.cs:10`); SimCli le pasa cada minuto como límite (`tools/SimCli/Program.cs:23-26,119`). `data/game/time/` tiene `time.jsonc` y su esquema; su comentario remite las franjas a la presentación.

## Criterios de aceptación
- [ ] CA-MON003-1: `data/game/time/day_bands.jsonc` con su esquema contiene los valores confirmados (D8): noche 22:00–06:00 con peso 0,06 [PREGUNTA: aplicada la recomendada: 0,06 es el peso que da Σ = 13,28 h de la tabla de tiempo], 07:30–12:00 y 13:30–17:00 con 0,6, el resto con 1. La carpeta de datos real carga sin errores.
- [ ] CA-MON003-2: se rechazan, con el error que nombra el dato: peso 0 o fuera de 0,02–1, franja de menos de 0,5 h de mundo, límite que no es múltiplo de `paso_mundo_s`, franjas que no cubren el día o se solapan, ninguna franja de peso 1.
- [ ] CA-MON003-3: GIVEN un horario por defecto de necesidades cuyo sueño o trabajo no cae en un límite de franja THEN la carga falla con un error del validador cruzado **del archivo de franjas** (que lee el de necesidades, nunca al revés: ADR-0007 punto 11).
- [ ] CA-MON003-4: `NeedsDefinitionValidator.Schedule` ya no recibe límites; SimCli no contiene ningún límite de franja; `DataFolderTests` y `WorldTimeDataTests` registran el archivo nuevo.
- [ ] CA-MON003-5: el hash de `data/` incluye o no el archivo según fija ADR-0007; un test lo fija sin cambiar la regla.

## Notas de implementación
- IDs y claves en inglés (`day_bands`, ADR-0026). La principal añade `day_bands` al glosario.
- `[PREGUNTA: aplicada la recomendada: las comprobaciones en tiempo real de la regla 11 (franja_min_real_s, latencia acotada, F4) van con la historia de velocidades de Presentación, porque sus parámetros aún no están en data/; aquí solo forma, cobertura y límites]`.
- Registrar una tabla de `data/` obliga a tocar `tools/SimCli/Program.cs`, `DataFolderTests` y `Time/WorldTimeDataTests`.

## Fuera de alcance
- Lista única del juego base (004). Uso de las franjas para el ritmo a 1x (Presentación).

## Archivos
- data/game/time/day_bands.jsonc (nuevo)
- data/game/time/day_bands.schema.json (nuevo)
- src/Content/DayBandsBinding.cs (nuevo; binding y validador cruzado)
- src/Content/NeedsScheduleRules.cs (se mueve la regla de límites o se borra)
- src/Content/NeedsDefinitionValidator.cs
- tools/SimCli/Program.cs
- tests/Simulation.Tests/Content/DataFolderTests.cs
- tests/Simulation.Tests/Time/WorldTimeDataTests.cs
- tests/Simulation.Tests/Content/DayBandsBindingTests.cs (nuevo)
- tests/Simulation.Tests/Settlers/Needs/NeedsDataBindings.cs y los tests que llaman a `Schedule(...)`

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Datos · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~DayBandsBindingTests|FullyQualifiedName~DataFolderTests"` → `Con error: 24, Superado: 4, Total: 28`; `System.NotImplementedException : The method or operation is not implemented.` (todos los `DayBandsBindingTests` y `DataFolder_LoadedWithItsBindings_HasNoErrors`).
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: ninguna.
- Desbloquea: 004.
- En paralelo con: 001, 002, 005, 006, 009, 016 (es de sesión admin).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (No cambia la simulación: cambia la validación de `data/`.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

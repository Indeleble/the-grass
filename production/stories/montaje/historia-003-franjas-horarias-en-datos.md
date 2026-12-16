# Historia 003: Franjas horarias en `data/` y su validador

> **Épica**: montaje (`production/epics/montaje.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Base
> **Tipo**: Datos
> **Estimación**: M
> **Rama**: main (sesión admin sin ventana, por indicación del prompt)
> **Sesión**: **admin** (toca `tools/SimCli/Program.cs`)
> **Versión del manifiesto**: 2026-12-12b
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
- [x] CA-MON003-1: `data/game/time/day_bands.jsonc` con su esquema contiene los valores confirmados (D8): noche 22:00–06:00 con peso 0,06 [PREGUNTA: aplicada la recomendada: 0,06 es el peso que da Σ = 13,28 h de la tabla de tiempo], 07:30–12:00 y 13:30–17:00 con 0,6, el resto con 1. La carpeta de datos real carga sin errores.
- [x] CA-MON003-2: se rechazan, con el error que nombra el dato: peso 0 o fuera de 0,02–1, franja de menos de 0,5 h de mundo, límite que no es múltiplo de `paso_mundo_s`, franjas que no cubren el día o se solapan, ninguna franja de peso 1.
- [x] CA-MON003-3: GIVEN un horario por defecto de necesidades cuyo sueño o trabajo no cae en un límite de franja THEN la carga falla con un error del validador cruzado **del archivo de franjas** (que lee el de necesidades, nunca al revés: ADR-0007 punto 11).
- [x] CA-MON003-4: `NeedsDefinitionValidator.Schedule` ya no recibe límites; SimCli no contiene ningún límite de franja; `DataFolderTests` y `WorldTimeDataTests` registran el archivo nuevo.
- [x] CA-MON003-5: el hash de `data/` incluye o no el archivo según fija ADR-0007; un test lo fija sin cambiar la regla.

## Notas de implementación
- IDs y claves en inglés (`day_bands`, ADR-0026). La principal añade `day_bands` al glosario.
- `[PREGUNTA: aplicada la recomendada: las comprobaciones en tiempo real de la regla 11 (franja_min_real_s, latencia acotada, F4) van con la historia de velocidades de Presentación, porque sus parámetros aún no están en data/; aquí solo forma, cobertura y límites]`.
- Registrar una tabla de `data/` obliga a tocar `tools/SimCli/Program.cs`, `DataFolderTests` y `Time/WorldTimeDataTests`.

## Fuera de alcance
- Lista única del juego base (004). Uso de las franjas para el ritmo a 1x (Presentación).

## Archivos
Seis sin contar tests:
- data/game/time/day_bands.jsonc (nuevo)
- data/game/time/day_bands.schema.json (nuevo)
- src/Content/DayBandsBinding.cs (nuevo)
- src/Content/NeedsScheduleRules.cs (pierde la regla de límites; `DayCoverage` compartido)
- src/Content/NeedsDefinitionValidator.cs
- tools/SimCli/Program.cs

Tests: DayBandsBindingTests (nuevo), DataFolderTests, WorldTimeDataTests, NeedsDataBindings, NeedsDefinitionTests (sus dos casos de límites pasan a DayBandsBindingTests).

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Datos · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~DayBandsBindingTests|FullyQualifiedName~DataFolderTests"` → `Con error: 24, Superado: 4, Total: 28`; `System.NotImplementedException : The method or operation is not implemented.` (todos los `DayBandsBindingTests` y `DataFolder_LoadedWithItsBindings_HasNoErrors`).
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` → Simulation 6837 pasan, 1 omitido, 0 fallan; Presentation 1119 pasan. Build sin warnings y `dotnet format --verify-no-changes` correcto.

## Dependencias
- Depende de: ninguna.
- Desbloquea: 004.
- En paralelo con: 001, 002, 005, 006, 009, 016 (es de sesión admin).

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (No cambia la simulación: cambia la validación de `data/`.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [x] /revisar-codigo aprobado.

## Revisión de código
Fecha: 2026-12-12 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: DayBandsBinding, NeedsScheduleRules, NeedsDefinitionValidator, Program
1. La cobertura del día estaba repetida en franjas y horario — Consecuencia: un arreglo en una no llegaba a la otra — Propuesta: arreglado en 3c9c8db9.
2. No se comprueban `franja_min_real_s`, `paso_real_max_s` ni el máximo de F4 (nota de la historia) — Consecuencia: datos con una franja que dura menos de lo mínimo en real cargan sin error — Propuesta: deuda (disparador: historia de velocidades de Presentación).
3. Binding y validador se registran por separado — Consecuencia: quien cargue las franjas sin el validador no comprueba nada — Propuesta: lo cubre la lista única (historia 004).

## Desviaciones
- Sin rama propia: commits en `main` (sesión admin sin ventana).
- `[PREGUNTA: aplicada la recomendada]` IDs de franja: `night`, `dawn`, `work_morning`, `midday`, `work_afternoon`, `evening`.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)

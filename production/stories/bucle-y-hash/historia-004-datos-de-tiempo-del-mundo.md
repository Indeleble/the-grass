# Historia 004: Datos de tiempo del mundo en `data/` y su validación

> **Épica**: bucle-y-hash (`production/epics/bucle-y-hash.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Datos
> **Estimación**: M
> **Rama**: sesion/dev-bucle-004
> **Versión del manifiesto**: 2026-12-05
> **Última actualización**: 2026-12-05

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), «Parámetros» y regla 13
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-33, CA-34 (parámetros del mundo; las franjas son de la historia 015)
**Requisitos**: TR-tiempo-001, TR-tiempo-002
**ADR**: ADR-0002 — Bucle, fases, orden y hash (estado: aprobado), D1; ADR-0007 — Datos y convenciones (estado: aprobado)
**Resumen del ADR**: `paso_mundo_s` = 60 y `pasos_por_s_max` son parámetros técnicos validados en `data/partida/tiempo`; el paso se guarda con la partida y los mods no lo parchean.
**Versión del ADR**: ADR-0002 2026-12-01
**Ensamblado**: Simulation (tipos), Content (carga)
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: datos validados al arrancar con esquema; unidad en el nombre del campo, `_mundo` al final; un solo dueño.
- Prohibido: valores de diseño en el código; mods parcheando `paso_mundo_s`.
- Límite: dentro del presupuesto de carga (2 s el juego base, a confirmar).

## Criterios de aceptación
- [x] CA-33: `dias_por_estacion` = 9 y 91 se rechazan nombrándolo; 10 y 90 se aceptan. — `Load_DaysPerSeasonOutOfRange_IsRejectedByName`, `Load_DaysPerSeasonAtItsLimits_IsAccepted`
- [x] CA-34: `hora_inicio_h` 05:59 y 10:01 se rechazan; 06:00 y 10:00 se aceptan; un valor no múltiplo del paso se rechaza. — `Load_StartTimeOutOfRangeOrFormat_IsRejectedByName`, `Load_StartTimeAtItsLimits_IsAccepted`, `Load_StartTimeThatIsNotAMultipleOfTheStep_IsRejectedByName`, `Load_StartTimeThatIsAMultipleOfALongStep_IsAccepted`
- [x] CA-B004-1: `paso_mundo_s` que no divide 86.400 y 1.800 se rechaza nombrándolo; `pasos_por_s_max` ≤ 0 también. — `Load_WorldStepThatDoesNotSplitTheDayAndHalfAnHour_IsRejectedByName`, `Load_WorldStepThatSplitsHalfAnHour_IsAccepted`, `Load_MaxStepsPerSecondOutOfRange_IsRejectedByName`, `Load_MaxStepsPerSecondAtItsLimits_IsAccepted`
- [x] Parseo: horas como `"hh:mm"` de `00:00` a `24:00`; se rechazan `"6:00"`, `"24:01"`, `"06:60"`, `"06:00:00"` y `""`; un error de datos entra en la lista de errores de la validación (mismo mecanismo que registro-de-contenido), sin recortar valores. — `TryParseTimeOfDay_HoursAndMinutes_GivesSecondsOfWorld`, `TryParseTimeOfDay_AnythingElse_IsRejected`, `Load_SeveralWrongValues_ReportsThemTogether`

## Notas de implementación
- Aquí solo los parámetros de la simulación: `paso_mundo_s`, `pasos_por_s_max`, `dias_por_estacion`, `hora_inicio_h`. Velocidades, franjas y opciones son datos de presentación (historia 015). `subpasos_por_dia_natural` y `R_h` los cargan las épicas de agua.
- Todo valor nuevo va a `data/partida/tiempo` con su esquema.
- Validación que le toca a esta historia (revisión de la historia 002, 2026-12-04; TD-024): `Calendar` no valida `startSecondOfDay`. Un valor negativo da una fecha imposible y uno que no sea múltiplo del paso hace que un paso cruce la medianoche. Hay que rechazarlo antes de que llegue al calendario (CA-34).

## Fuera de alcance
- Historia 015: validación de franjas y velocidades.

## Archivos
- data/partida/tiempo/tiempo.jsonc
- data/partida/tiempo/tiempo.schema.json
- src/Simulation/Time/WorldTimeParameters.cs
- src/Content/WorldTimeBinding.cs
- tests/Simulation.Tests/Time/WorldTimeDataTests.cs
- tests/Simulation.Tests/Datos/DataFolderTests.cs

*Cambio respecto a la historia redactada: el esquema va junto a su archivo (convención de registro-de-contenido 011 y 023), no en `data/esquemas/`. Permiso del usuario para crear `data/partida/tiempo/`: concedido el 2026-12-05.*

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Datos · **Exigido**: el test que valida `data/` contra su esquema, en verde.
**Fallo inicial** (lo rellena /dev-story):

```
dotnet test tests/Simulation.Tests/Simulation.Tests.csproj --filter "FullyQualifiedName~WorldTimeDataTests|FullyQualifiedName~DataFolderTests"

DataFolderTests.DataFolder_LoadedWithItsBindings_HasNoErrors [FAIL]
   No data folder at C:\GameDev\The Grass\.claude\worktrees\dev-bucle-004\data
WorldTimeDataTests.Load_StartTimeAtItsLimits_IsAccepted(written: "\"10:00\"", expected: 36000) [FAIL]
   System.NotImplementedException : The method or operation is not implemented.  (WorldTimeBinding.get_Validator)
WorldTimeDataTests.TryParseTimeOfDay_AnythingElse_IsRejected(text: "24:01") [FAIL]
   System.NotImplementedException : The method or operation is not implemented.  (WorldTimeBinding.TryParseTimeOfDay)

Con error! - Con error: 60, Superado: 0, Omitido: 0, Total: 60
```
**Verde final** (lo rellena /dev-story):

```
dotnet build TheGrass.sln --no-incremental     0 advertencias, 0 errores
dotnet format TheGrass.sln --verify-no-changes sin cambios
dotnet test TheGrass.sln                       Presentation.Tests 55/55 · Simulation.Tests 2396/2396
```

**Revisión de código** (2026-12-05, en la misma sesión, sin subagentes): APPROVED WITH SUGGESTIONS. Corregido: un test duplicado.

## Desviaciones
- `/soak-test` aplazado hasta que exista SimCli (decisión del usuario; desviación aceptada).
- `/story-readiness` no se ejecutó antes de implementar.
- Manifiesto actualizado en la historia de 2026-12-03c a 2026-12-05 (decisión del usuario). La versión de ADR-0002 coincide.
- El esquema va en `data/partida/tiempo/`, no en `data/esquemas/` (ver «Archivos»).
- La nota sobre TD-024 de «Notas de implementación» ya estaba resuelta por la historia 027: `Calendar` valida `startSecondOfDay`. Aquí se rechaza además en la carga, antes de que llegue al calendario.

## Decisiones propias
- Nombre de los parámetros en el `ContentSet`: `tiempo` (`WorldTimeBinding.Name`).
- Los rangos de `dias_por_estacion` y `hora_inicio_h` (este como expresión regular) están en el esquema, no en el código.
- La divisibilidad del paso y el múltiplo de `hora_inicio_h` son un `ICrossValidator` (`tiempo.paso`), para dar línea y clave. Quien cargue debe pasar `WorldTimeBinding.Parameters` y `WorldTimeBinding.Validator`.
- Con un paso no válido no se añade además el error de que la hora no es múltiplo.
- `pasos_por_s_max` no tiene máximo de diseño: el del esquema es el del entero de 32 bits.
- `paso_mundo_s` admite `60.0` (es un entero para JSON Schema).
- Los tres campos numéricos son `x-clase: natural`; el dueño del esquema es `tiempo`.

## Dependencias
- Depende de: production/stories/bucle-y-hash/historia-002-reloj-y-calendario.md; production/stories/registro-de-contenido/historia-011-cargador-de-contenido.md; production/stories/registro-de-contenido/historia-023-parametros-sueltos-y-fallos-del-cargador.md
- Va antes: production/stories/registro-de-contenido/historia-019-comprobaciones-de-esquemas.md (primeros esquemas en `data/`, triaje 2026-12-04)
- Condición previa (permiso del usuario, no concedido): carpeta nueva `data/partida/tiempo/`.
- Desbloquea: historia 012 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. — no ejecutado (no existe SimCli): desviación aceptada por el usuario.
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. — N/A, no cambia nada visible.
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-05 · **Veredicto**: COMPLETE WITH NOTES · **Criterios**: 4 de 4 (aplazados: ninguno)
**Evidencias** (repetidas al cerrar): `dotnet build TheGrass.sln --no-incremental` con 0 advertencias y 0 errores; `dotnet test TheGrass.sln` con Presentation.Tests 55/55 y Simulation.Tests 2396/2396; `dotnet format TheGrass.sln --verify-no-changes` sin cambios; `a6593b6` (test) va antes que `6c1afb5` (feat) y el refactor `6b6e2be` va aparte. 6 archivos de código, datos y tests, los de «Archivos».
**Desviaciones** (aceptadas por el usuario): soak NOT ASSESSED hasta que exista SimCli; sin `/story-readiness`; manifiesto 2026-12-05; esquema junto a su archivo. Al cerrar se quitó de «Pruebas» la referencia a CA-35c: ninguno de sus parámetros es de esta historia.
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS, ejecutado en la sesión de desarrollo, sin cambios obligatorios. Sugerencias 1 (regla de 1800 s duplicada) y 2 (el validador se pasa aparte): las anota la sesión principal como deuda técnica. Sugerencia 3: descartada. · **Captura revisada por**: N/A

## Decisiones fuera del diseño
- Las de «Decisiones propias» (en `src/Content/WorldTimeBinding.cs` y `data/partida/tiempo/tiempo.schema.json`) · se cierra con lo aplicado, 2026-12-05; **pendientes de confirmación expresa del usuario**.

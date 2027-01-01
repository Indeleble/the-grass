# Historia 052: Un plano de acequias se construye con un solo comando, entero o nada

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), fila OH2
> **Estado**: Hecha (2027-01-01)
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r1196-un-comando
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-30 (arreglados los 3 hallazgos de la revisión previa; falta el repaso del revisor)

## Contexto
**Origen**: la especificación aprobada exige «un solo comando atómico por plano», que «se rechaza entero» (`interfaz/herramientas-de-trazado/extension.md`, regla 27; decisión del usuario, 2026-11-30). Hoy `ditches.build` lleva un trazo y el evaluador arma uno por trazo: si entre la vista previa y el paso algo ocupa el segundo, se construye solo el primero.
**ADR**: ADR-0020 (aprobado), D2; ADR-0011 (aprobado), comandos.
**Ensamblados**: Simulation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [x] `ditches.build` versión 3 lleva una lista de trazos; el códec la escribe y la lee, y la versión 2 se rechaza `[PREGUNTA: aplicada la recomendada: sin partidas ni repeticiones publicadas, no se migra]`. — `Codec_ReadsBackWhatItWrites`, `Codec_AnEarlierVersion_IsRefused`.
- [x] Cada trazo se comprueba viendo las caras de los anteriores del mismo comando; dos trazos que comparten una cara se rechazan. — `Build_TwoTracesThatShareAFace_IsRejected`, `Build_TwoTracesThatMeetAtAnEnd_IsAccepted`.
- [x] Si un trazo falla, no se construye ninguno y el motivo dice qué trazo es. — `Build_TwoTracesWithTheSecondOccupied_BuildsNoneAndNamesTheSecond`, `CodeOf_AReasonOfATrace_SaysWhichTrace`.
- [x] El evaluador devuelve un solo comando por plano, y el de ida (evaluar → comando → manejar) sigue sin rechazo. — `Evaluate_APlanOfTwoTraces_GivesOneCommandThatBuildsBoth`, `Evaluate_APlanWithATraceThatCannotBeBuilt_GivesNoCommand`, `Evaluate_AnEmptyPlan_GivesNoCommand`.
- [x] Una lista vacía se rechaza. — `Emit_AnOrderWithoutTraces_Throws` (defecto del emisor, como un trazo mal formado).

## Archivos
Producción: 6 (≤ 6).
- src/Simulation/HydraulicWorks/BuildDitchCommands.cs
- src/Simulation/HydraulicWorks/BuildDitchCodecs.cs
- src/Simulation/HydraulicWorks/BuildDitchHandler.cs
- src/Simulation/HydraulicWorks/DitchReasons.cs
- src/Simulation/Preview/DitchPlanEvaluator.cs
- src/Simulation/Roads/BuildRoadCommands.cs (caso parecido al hallazgo 3: qué tramo está mal formado)

Tests: `HydraulicWorks/BuildDitchTests.cs`, `Preview/DitchPlanEvaluatorTests.cs`, `Session/SessionDitchesTests.cs`, `Roads/BuildRoadTests.cs`.

## Decisiones propias
- `[PREGUNTA: aplicada la recomendada]` El trazo que falla va en el número de motivo: `trazo × 1000 + número de hoy`, con el primer trazo igual que antes. `DitchReasons.TryRead` es la inversa, para quien muestre el rechazo (015 y montaje 043).
- El resultado del comando es el id de la primera acequia nueva; las demás le siguen en el orden de los trazos (`BuildDitchHandler.cs`).
- La lista vacía y un trazo mal formado, sea cual sea su puesto, son defecto del emisor (excepción al emitir), no un rechazo con motivo (`BuildDitchCommands.cs`). El error dice el puesto del trazo, contado desde 0 como en el número de motivo.
- La vista previa sigue viendo las caras planeadas por `CaptureTerrainReader`; el manejador, por un lector de caras propio de `DitchSurvey`. Las dos vías tienen test.

## Qué cambia en el hash, la huella y el soak
La huella de las órdenes de construir acequia. Sin acequias, nada.

## Dependencias
- Depende de: 014.
- Desbloquea: 041 y 015.

## Evidencias
**Fallo inicial** (con las firmas nuevas que solo atienden el primer trazo):
`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~BuildDitchTests|FullyQualifiedName~DitchPlanEvaluatorTests|FullyQualifiedName~SessionDitch" -m:1` → 12 fallan, 126 pasan.
```
Build_TwoTracesWithTheSecondOccupied_BuildsNoneAndNamesTheSecond  Assert.False() Failure  Expected: False  Actual: True
Build_TwoTraces_BuildsBothAndGivesTheIdOfTheFirst                 Expected: 2  Actual: 1
Build_TwoTracesThatShareAFace_IsRejected                          Expected: False  Actual: True
CodeOf_AReasonOfATrace_SaysWhichTrace(1)                          Expected: 1007  Actual: 7
Emit_AnOrderWithoutTraces_Throws                                  No exception was thrown
Codec_AnEarlierVersion_IsRefused(2)                               Expected: 3  Actual: 2
Evaluate_APlanOfTwoTraces_GivesOneCommandThatBuildsBoth           Expected: 2  Actual: 1
```

**Verde final** (2026-12-30):
- `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1` → Simulation 12170 pasan, 1 omitido; Presentation 3810 pasan; 0 fallan.
- Lentas en Release: `HydraulicWorks` y `Preview` no tienen ninguna.
- `dotnet format --verify-no-changes` limpio. `comprobar-deuda.ps1 -Rama`: sin deuda abierta.
- SimCli `--seed 1 --days 1` (Release, 8 hilos): día 1 12:00 `53c88b320adbd892`, el esperado.

### Arreglos de la revisión previa (2026-12-30)
**Fallo inicial** (`BuildDitchTests` y `BuildRoadTests`; `TryRead` con firma y sin cuerpo): 8 fallan, 139 pasan.
```
Emit_ATraceWithAnUnsetArray_ThrowsNamingTheTrace(0 y 1)      Pins, Faces: No exception was thrown
TryRead_TheCodeOfEveryReason_GivesBackTheReasonAndTheTrace   Expected: True  Actual: False
Emit_ASecondTraceOfANegativeType_ThrowsNamingTheTrace        Not found: "trace 1: its type is out of range"
CheckShape_AMalformedSecondSection_NamesIt                   Expected start: "section 1: an array of it is unset"
```
**Verde final**: rápidas de los dos proyectos de la solución, Simulation 12186 pasan (1 omitido) y Presentation 3810; 0 fallan. Build sin avisos. SimCli `--seed 1 --days 1` (Release, 8 hilos): día 1 12:00 `53c88b320adbd892`, sin cambio.

## Revisión de código
**Repaso propio** de la sesión de desarrollo sobre el diff (sin subagentes): sin defectos abiertos. Comprobado que
el editor del terreno valida cada canal por separado, así que aplicar los trazos uno tras otro no puede fallar
después de validarlos. La revisión independiente (`previa-r1196-un-comando.md`) dio
3 hallazgos, los tres arreglados con su test antes. Repaso (r1201): APROBADA.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2027-01-01 (cierre en lote) · **Evidencias**: 2027-01-01-bateria-b.md (commit 83dfdbe29), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote del 2027-01-01: el usuario acepta las decisiones propias (trazado, huecos, plano que cambia, sentido, a nivel, escalon al continuar, cambio de ancho u hondo). El sentido del agua es reversible (regla 3). 017h aceptada por ahora.

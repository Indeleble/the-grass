# Historia 052: Un plano de acequias se construye con un solo comando, entero o nada

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), fila OH2
> **Estado**: En curso
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r1196-un-comando
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-30 (en curso: retomada tras el bloqueo, con `main` integrado)

## Contexto
**Origen**: la especificación aprobada exige «un solo comando atómico por plano», que «se rechaza entero» (`interfaz/herramientas-de-trazado/extension.md`, regla 27; decisión del usuario, 2026-11-30). Hoy `ditches.build` lleva un trazo y el evaluador arma uno por trazo: si entre la vista previa y el paso algo ocupa el segundo, se construye solo el primero.
**ADR**: ADR-0020 (aprobado), D2; ADR-0011 (aprobado), comandos.
**Ensamblados**: Simulation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] `ditches.build` versión 3 lleva una lista de trazos; el códec la escribe y la lee, y la versión 2 se rechaza `[PREGUNTA: aplicada la recomendada: sin partidas ni repeticiones publicadas, no se migra]`. Test antes (aserción que falla: dos acequias con la segunda ocupada dejan construida la primera).
- [ ] Cada trazo se comprueba viendo las caras de los anteriores del mismo comando; dos trazos que comparten una cara se rechazan.
- [ ] Si un trazo falla, no se construye ninguno y el motivo dice qué trazo es.
- [ ] El evaluador devuelve un solo comando por plano, y el de ida (evaluar → comando → manejar) sigue sin rechazo.
- [ ] Una lista vacía se rechaza.

## Archivos
Producción: 4 (≤ 5).
- src/Simulation/HydraulicWorks/BuildDitchCommands.cs
- src/Simulation/HydraulicWorks/BuildDitchCodecs.cs
- src/Simulation/HydraulicWorks/BuildDitchHandler.cs
- src/Simulation/Preview/DitchPlanEvaluator.cs

Tests: `tests/Simulation.Tests/HydraulicWorks/BuildDitchTests.cs`, `Preview/DitchPlanEvaluatorTests.cs`.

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

**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

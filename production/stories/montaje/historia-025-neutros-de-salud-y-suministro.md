# Historia 025: Neutros de salud, riesgo extra y suministro declarados (D23 y D24)

> **Épica**: montaje (`production/epics/montaje.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: main (sesión admin)
> **Sesión**: admin (nota en ADR aprobado)
> **Versión del manifiesto**: 2026-12-12b (incluye ADR-0029)
> **Última actualización**: 2026-12-12

## Contexto
**Especificación**: transversal
**Requisitos**: TR-tiempo-006
**ADR**: ADR-0029 (aprobado), D7
**Origen**: decisiones D23 y D24 (`production/informes/decisiones-2026-12-12.md`); revisión de la raíz, I-1 e I-3.

## Criterios de aceptación
- [x] CA-MON025-1 (D23): `UnmountedHealth` pasa a llamarse `AbsentEffectiveHealth` y vive con los demás neutros; es la única excepción de CA-MON009-2 (recibe un `Ratio`, los puntos de referencia de `lifecycle.jsonc`, y no tiene más campos que ese).
- [x] CA-MON025-2 (D24): el riesgo extra de muerte es un puerto de `SessionPorts` (`IExtraDeathRisk`), neutro `AbsentExtraDeathRisk` (0); mientras esté, `health` sale en `AbsentSystems`. Un puerto sustituido llega al riesgo.
- [x] CA-MON025-3 (D24): el suministro de necesidades es un puerto (`INeedSupply`), neutro `AbsentNeedSupply`; `needs_resources_bridge` sale en la lista mientras falte el suministro o las reservas. Un puerto sustituido recibe los consumos.
- [x] CA-MON025-4 (D24): la casilla de casa es un puerto (`IHomeCellSource`) con neutro, y `buildings` sale en la lista mientras esté, aunque las demás viviendas sean reales.
- [x] CA-MON025-5 (D23, D24): nota posterior en ADR-0029 D7.

## Notas de implementación
- `[PREGUNTA: aplicada la recomendada]` La casilla de casa ya se declaraba dentro de `buildings`; no se añade una entrada aparte.
- `[PREGUNTA: aplicada la recomendada]` Identificador nuevo `health` para el riesgo extra (glosario).

## Archivos
- src/Simulation/Settlers/Needs/HealthInputs.cs
- src/Simulation/Session/SessionPorts.cs
- src/Simulation/Session/AbsentPorts.cs
- src/Simulation/Session/SessionStates.cs
- src/Simulation/Session/SessionProcesses.cs
- src/Simulation/Settlers/Needs/NeedService.cs (`INeedSupply`)
- docs/40-decisiones/adr-0029-raiz-de-composicion-de-la-partida.md (nota)

**Desviación:** 6 archivos de código más la nota del ADR (y dos filas del glosario): uno por encima del límite si el ADR cuenta.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~Tests.Session"`, 6 fallan y 34 pasan: `NotImplementedException` en `ExtraDeathRisk_Neutral_AddsNothing`; falta `health` en las dos listas de ausentes; el puente sale de la lista solo con las reservas; `ARealExtraDeathRisk…` obtiene 0/1 y `ARealSupply…` no recibe el consumo.
**Verde final** (lo rellena /dev-story): 2026-12-12, `dotnet build` sin avisos, `dotnet format --verify-no-changes` y `dotnet test TheGrass.sln` completo (con 024, 025 y 026): Simulation 6960 superados, 0 fallos, 1 omitido; Presentation 1119 superados. Sin soak (sin línea base).

## Revisión de código
Ver la historia 024 (revisión conjunta de 024, 025 y 026).

## Dependencias
- Depende de: 010a, 024.
- Desbloquea: cierre de 010a, 011.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Sin línea base hasta 017: desviación.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [x] /revisar-codigo aprobado.

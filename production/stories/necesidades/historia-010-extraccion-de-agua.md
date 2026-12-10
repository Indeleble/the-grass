# Historia 010: Extracción de agua y saldo diferido

> **Épica**: necesidades (`production/epics/necesidades.md`)
> **Estado**: Hecha
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/cadena-necesidades
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-10

## Contexto
**Especificación**: `docs/10-sistemas/colonos/necesidades/especificacion.md` (estado: aprobado), regla 13 y regla 21, casos 4
**Pruebas**: `docs/10-sistemas/colonos/necesidades/pruebas.md`, casos CA-29, CA-30, CA-59 y CA-101
**Requisitos**: TR-nec-002, TR-nec-005
**ADR**: ADR-0003 — Comandos (estado: aprobado); ADR-0004 — Números exactos (estado: aprobado)
**Resumen del ADR**: el agua se extrae por comando a hidrología, que responde con lo servido; el aporte de vuelta al valle va a la celda del hogar en el paso diario.
**Versión del ADR**: vigentes al 2026-12-09
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: la extracción es una petición a hidrología y el nivel sube por lo recibido; el aporte del día va a la celda del hogar que tenía el colono.
- Prohibido: crear agua; escribir en el estado de hidrología.
- Límite: O(colonos que beben) por paso.

## Criterios de aceptación
- [x] CA-29 (`DepositDay_ThreeLitresDrunkInADay_…`): GIVEN un adulto que bebe 3 l en un día completo WHEN se cierra el día THEN hay extracciones por 3,0 l y, en el paso diario, un aporte de 3,0 l a la celda de su hogar emitido por este sistema.
- [ ] **Parcial** (TD-321: con 0 l eligen al acabar el servicio en curso, unos 6 pasos, no en el paso siguiente) CA-30 (`Receive_ACellWithHalfOfWhatThreeAsk_…`, `Receive_AnEmptyCell_…`): GIVEN una celda con 1,5 l y tres colonos que piden 1,5, 1,0 y 0,5 l WHEN se aplican las extracciones THEN cada uno recibe la misma fracción (0,5) de lo que pidió, sus niveles suben 24, 16 y 8 y ninguno es rechazado; con la celda a 0 los tres reciben 0 y eligen de nuevo en el paso siguiente.
- [x] CA-59 (`Receive_TheStepAfterDrinking_…`; el desgaste, `NeedsWearTests`): GIVEN un colono que decide beber en `t` WHEN se aplica THEN el nivel sube en la fase 1 de `t + 1`; con `factor_calendario` 1x, 5x o 50x el agua baja 4 puntos por cada 24 h de mundo sin escalar.
- [x] CA-101 (`DepositDay_AnAnswerStillPending_…`, `DepositDay_TheDrinkerDiedBeforeTheAnswer_…`): GIVEN un doble de hidrología que devuelve lo servido R pasos después, con la extracción emitida justo antes del paso diario WHEN corre ese paso THEN el nivel aún no ha subido, el colono no pide otra vez y el aporte no incluye esos 1,5 l; al llegar la respuesta sube el nivel y los 1,5 l van en el aporte del paso diario siguiente (también si el colono murió, a la celda que tenía).
- [x] Determinismo: el reparto proporcional no depende del orden (`SendWithdrawals_InAnyOrderOfSettlers_…`; el reparto es de hidrología, ADR-0020 D7, y aquí lo hace el doble).
- [x] Rendimiento: sin impacto esperado — acotado por los que beben (solo se trabaja por trago y por celda de hogar).

## Notas de implementación
- Contrato con hidrología (W11 y CA-15h): se usa un doble hasta que exista su épica.
Todo valor nuevo va a `data/` (`needs.jsonc` → tope de extracción por servicio).

## Fuera de alcance
- Historia 009: la elección de la celda; historia 006: la cantidad de la sed.

## Archivos
- src/Simulation/Settlers/Needs/WaterExtraction.cs
- src/Simulation/Settlers/Needs/IWaterSource.cs
- src/Simulation/Settlers/Needs/SourceSelection.cs (declara `IDrinkers`; sin cambio de comportamiento)
- tests/Simulation.Tests/Settlers/Needs/WaterExtractionTests.cs

## Decisiones y desviaciones
- Decidido (2026-12-10): el agua vuelve a la celda del hogar que tenía el colono **al beber**, aunque se mude antes del paso diario.
- Decidido (2026-12-10): lo que no completa una unidad de 0,1 l se arrastra por colono al trago siguiente (ADR-0004); se olvida si muere (no había salido de la celda).
- Decidido (2026-12-10): con 0 l servidos, el colono vuelve a elegir al terminar el servicio en curso (regla 28.1), no en el paso exacto siguiente a la respuesta; CA-30 queda parcial.
- Las extracciones se emiten una vez por paso (`SendWithdrawals`), tras decidir todos, ordenadas por colono.
- Sin hidrología, `IWaterSource` hace de puerto en lugar de sus comandos (ADR-0003); desviación menor.
- El tope por servicio ya estaba en `data/` (`max_units_per_service`, 1,5 l): no hay datos nuevos.
- CA-30 se prueba con k = 2: con k = 1, 0,75 l no es múltiplo de 0,1 l.
- Soak aplazado (no existe SimCli).
- `/story-readiness` no se ejecutó en esta sesión.

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde, más `/soak-test` si cambia la simulación (sin SimCli: desviación anotada).
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter WaterExtractionTests` (esqueleto sin comportamiento):
```
System.NotImplementedException : The method or operation is not implemented.
  at WaterExtraction.SendWithdrawals(IDrinkers drinkers) (y Consume, Receive, SettlerDied, DepositDay)
Con error: 16, Superado: 0, Omitido: 0, Total: 16
```
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` — Simulation 4339/4339, Presentation 605/605 (16 de `WaterExtractionTests`); `dotnet build` sin warnings; `dotnet format --verify-no-changes` limpio. El primer verde necesitó corregir el arnés de los tests (commit `671cfa40`, antes del `feat`).

## Revisión de código
Fecha: 2026-12-10 · Veredicto: APPROVED WITH SUGGESTIONS (autorrevisión) · Archivos: `WaterExtraction.cs`, `IWaterSource.cs`, `SourceSelection.cs`, `WaterExtractionTests.cs`
1. Nada llama aún a `SendWithdrawals` (tras decidir todos), `Receive` (fase 1, y `NeedService.Served` solo si el colono vive) ni `DepositDay` (paso diario, tras Inundado) — Consecuencia: el agua no se extrae ni vuelve hasta que se cablee — Propuesta: deuda (disparador: historia que monte el paso de necesidades).
2. `IWaterSource` sustituye a los comandos de hidrología — Consecuencia: al llegar hidrología habrá que declarar `Withdraw`/`Deposit` como comandos suyos — Propuesta: deuda (disparador: épica de hidrología).
3. `pruebas.md` CA-59 dice «4 puntos por cada 24 h», pero el desgaste es 4 puntos por hora (`wear_per_h`) — Consecuencia: criterio equívoco para quien lo vuelva a probar — Propuesta: arreglar en la pasada de documentos.

## Dependencias
- Depende de: 006, 009; hidrología (épica sin crear: doble)
- Desbloquea: 016

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. — Aplazado: no existe SimCli (desviación aceptada).
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. — N/A: no cambia lo visible.
- [ ] /revisar-codigo aprobado. — No ejecutada: solo autorrevisión de la sesión que implementó, sin contexto limpio.

## Notas de cierre
**Cerrada**: 2026-12-10 · **Criterios**: 5 de 6 (CA-30 parcial, TD-321) · **Desviaciones**: sin soak (no existe SimCli); revisión sin contexto limpio ni `/revisar-codigo`; `IWaterSource` en lugar de comandos de hidrología (TD-320) · **Evidencias**: `WaterExtractionTests`; tras `git merge main`, 4.701 tests de simulación y 605 de presentación en verde, build sin warnings y formato limpio; en el historial, `02740a94` (test) antes que `d750f792` (feat). Deuda: TD-319 a TD-321.
**Revisión**: autorrevisión APPROVED WITH SUGGESTIONS · **Captura revisada por**: N/A
**Para la pasada de documentos** (`pruebas.md` sin editar): CA-59 dice «4 puntos por cada 24 h» y el dato es por hora (`wear_per_h`); CA-30 pide cantidades que con k = 1 no son múltiplos de 0,1 l.

## Decisiones fuera del diseño
- El agua vuelve a la celda del hogar que tenía el colono al beber (`WaterExtraction.cs`) · se queda, 2026-12-10
- La fracción menor de 0,1 l se arrastra al trago siguiente (`WaterExtraction.cs`) · se queda, 2026-12-10
- Con 0 l servidos se vuelve a elegir al acabar el servicio en curso (`WaterExtraction.cs`) · se queda, 2026-12-10

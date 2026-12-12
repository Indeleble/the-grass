# Historia 024: La raíz admite cargar — no empieza partida de necesidades ni retiene piezas sustituidas

> **Épica**: montaje (`production/epics/montaje.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: main (sesión admin)
> **Sesión**: admin
> **Versión del manifiesto**: 2026-12-12b (incluye ADR-0029)
> **Última actualización**: 2026-12-12

## Contexto
**Especificación**: `docs/10-sistemas/partida/guardado` (aprobada)
**Requisitos**: TR-guardado-002, TR-partida-002
**ADR**: ADR-0029 (aprobado), D2; ADR-0012 (aprobado), D2
**Origen**: `production/informes/revisiones/codigo-raiz-2026-12-12.md`, B-1 y B-2. Antes de 011.

## Criterios de aceptación
- [x] CA-MON024-1 (B-1): GIVEN un guardado THEN una raíz montada con la petición marcada como carga (`SessionRequest.LoadsASave`) lo restaura sin error y da el mismo hash que la partida guardada.
- [x] CA-MON024-2 (B-2): GIVEN una partida cargada WHEN muere un colono, nace otro y se pide una jornada (`needs.set_workday`) y pasa un día THEN el hash es el de la partida sin guardar.
- [x] CA-MON024-3 (B-2): tras cargar, el riesgo de muerte y la concepción leen las carencias de las partes cargadas.
- [x] CA-MON024-4: sin la marca, `Build` empieza una partida nueva como hasta ahora.

## Notas de implementación
- Las piezas que dependen de las partes o reglas de necesidades las leen al usarse, en un solo archivo de la raíz.
- `needs.step` toma la definición de `data/` al montar y lee las partes en cada paso: desgaste y servicio siguen a `data/` por diseño (solo se guardan umbrales, franjas y jornada), así que el punto 4 de B-2 no es una divergencia.

## Fuera de alcance
- `WorldLoader`, mods, `StandAt`, registro de órdenes y contador de pasos (011).

## Archivos
- src/Simulation/Session/GameSession.cs
- src/Simulation/Session/SessionStates.cs
- src/Simulation/Session/SessionNeedsViews.cs (nuevo)
- src/Simulation/Session/SessionProcesses.cs
- tests/Simulation.Tests/Session/SessionLoadTests.cs (nuevo)

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~SessionLoadTests"`, 3 fallan y 1 pasa (CA-4, comportamiento ya existente): `System.InvalidOperationException : Needs can only be loaded before the game starts.` en `Restore_IntoAWorldBuiltToLoad…`, `ADeathABirthAndAWorkday…` y `Health_AfterLoading…`.
**Verde final** (lo rellena /dev-story): 2026-12-12, `dotnet build` sin avisos, `dotnet format --verify-no-changes` y `dotnet test TheGrass.sln` completo (con 024, 025 y 026): Simulation 6960 superados, 0 fallos, 1 omitido; Presentation 1119 superados. Sin soak (sin línea base).

## Revisión de código
Fecha: 2026-12-12 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: historias 024, 025 y 026 (`Session/*`, `LifecycleDailyProcess.cs`, `DeprivationDeath.cs`, `HealthInputs.cs`, `NeedService.cs`). Revisión de la propia sesión, sin contexto limpio.
1. `needs.shelter` solo excluye a los sorteados, no a quien ya muere de privación — Consecuencia: con viviendas reales, puede recibir una plaza que queda libre hasta el día siguiente — Propuesta: historia 019/edificios o la primera que monte `IHousingPlaces`.
2. `LifecycleDailyProcess.Run` pasa de 30 líneas — Consecuencia: cuesta algo más leer el orden — Propuesta: extraer el caso de un colono si vuelve a crecer.
3. El cargador de ADR-0012 devuelve posiciones de tabla y el códec de ciclo de vida espera códigos en `death_causes`, que nadie registra — Consecuencia: la carga por `WorldLoader` fallaría o cambiaría causas de muerte — Propuesta: CA-MON011-8.

## Dependencias
- Depende de: 010a.
- Desbloquea: 011.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Sin línea base hasta 017: desviación.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [x] /revisar-codigo aprobado.

# Historia 024: La raíz admite cargar — no empieza partida de necesidades ni retiene piezas sustituidas

> **Épica**: montaje (`production/epics/montaje.md`)
> **Estado**: En curso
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
- [ ] CA-MON024-1 (B-1): GIVEN un guardado THEN una raíz montada con la petición marcada como carga (`SessionRequest.LoadsASave`) lo restaura sin error y da el mismo hash que la partida guardada.
- [ ] CA-MON024-2 (B-2): GIVEN una partida cargada WHEN muere un colono, nace otro y se pide una jornada (`needs.set_workday`) y pasa un día THEN el hash es el de la partida sin guardar.
- [ ] CA-MON024-3 (B-2): tras cargar, el riesgo de muerte y la concepción leen las carencias de las partes cargadas.
- [ ] CA-MON024-4: sin la marca, `Build` empieza una partida nueva como hasta ahora.

## Notas de implementación
- Las piezas que dependen de las partes o reglas de necesidades las leen al usarse, en un solo archivo de la raíz.
- `needs.step` no cambia: desgaste y servicio siguen a `data/` por diseño (solo se guardan umbrales, franjas y jornada) y lee las partes en cada paso, así que el punto 4 de B-2 no es una divergencia.

## Fuera de alcance
- `WorldLoader`, mods, `StandAt`, registro de órdenes y contador de pasos (011).

## Archivos
- src/Simulation/Session/GameSession.cs
- src/Simulation/Session/SessionStates.cs
- src/Simulation/Session/SessionNeedsViews.cs (nuevo)
- tests/Simulation.Tests/Session/SessionLoadTests.cs (nuevo)

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~SessionLoadTests"`, 3 fallan y 1 pasa (CA-4, comportamiento ya existente): `System.InvalidOperationException : Needs can only be loaded before the game starts.` en `Restore_IntoAWorldBuiltToLoad…`, `ADeathABirthAndAWorkday…` y `Health_AfterLoading…`.
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 010a.
- Desbloquea: 011.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Sin línea base hasta 017: desviación.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

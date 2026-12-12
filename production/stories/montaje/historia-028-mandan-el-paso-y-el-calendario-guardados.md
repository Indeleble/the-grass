# Historia 028: Al cargar mandan el paso del mundo y el calendario guardados

> **Épica**: montaje (`production/epics/montaje.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: main (sesión admin sin ventana)
> **Sesión**: normal
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-12

## Contexto
**Requisitos**: TR-tiempo-014, TR-guardado-002
**ADR**: ADR-0012 (aprobado), D3, D10; ADR-0029 (aprobado), D2
**Resumen del ADR**: `paso_mundo_s` de la cabecera manda sobre `data/`; el calendario es estado del sistema de tiempo, va en su sección y manda sobre `data/`.
**Ensamblado**: Simulation
**Resuelve**: I-2 de la [revisión de la carga](../../informes/revisiones/codigo-carga-2026-12-12.md); TD-439 (salvo los subpasos).

## Criterios de aceptación
- [ ] CA-MON028-1: GIVEN un guardado y un `data/` con otro paso del mundo THEN la partida cargada avanza con el del guardado: misma fecha y mismo hash que la nunca guardada tras un día.
- [ ] CA-MON028-2: lo mismo con otros días por estación y otra hora de inicio.
- [ ] CA-MON028-3: GIVEN una sección del reloj con un calendario imposible o con otra `StateVersion` THEN `Damaged`, nombrando `loop.clock`.

## Notas de implementación
- La sección `loop.clock` pasa a la versión 2 con días por estación y segundo de inicio (ADR-0012 D10: sin compatibilidad hasta el vertical slice). Entran en el hash.
- El calendario se lee de la sección antes de montar, porque el montaje lo necesita.
- `subpasos_por_dia_natural`: hoy nada en `Simulation` los consume (el agua aún no los recibe por la raíz); no hay nada que imponer. Queda en deuda.

## Fuera de alcance
- El paso que usa la presentación (013) y los subpasos del agua.

## Archivos
- src/Simulation/Loop/SimulationWorld.cs
- src/Simulation/Loop/SimulationStep.cs
- src/Simulation/Session/GameSession.cs
- src/Simulation/Session/SessionLoad.cs
- tests: `Session/SessionLoadTimeTests.cs` (nuevo)

## Evidencias
**Fallo inicial** (`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~SessionLoadTimeTests"`): `Con error: 6, Superado: 0`. Las fechas difieren (p. ej. paso distinto: esperado día 1, 64800 s; obtenido día 2, 21600 s) y los guardados con reloj imposible o antiguo no dan `Damaged` de `loop.clock`.
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 027 (mismo archivo).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

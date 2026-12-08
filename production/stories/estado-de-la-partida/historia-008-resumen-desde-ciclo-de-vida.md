# Historia 008: Resumen del final con los datos de ciclo de vida

> **Épica**: estado-de-la-partida (`production/epics/estado-de-la-partida.md`)
> **Estado**: Bloqueada — ciclo de vida (épica sin crear): «Colonia extinta» y datos del resumen
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/estado-de-la-partida-008-resumen-desde-ciclo-de-vida
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/partida/inicio-y-fin/especificacion.md` (estado: aprobado), regla 12; casos 8 y 9
**Pruebas**: `docs/10-sistemas/partida/inicio-y-fin/pruebas.md`, CA-26, CA-29, CA-38
**Requisitos**: TR-partida-004
**ADR**: ADR-0010 (D11, aprobado); ADR-0006 (aprobado)
**Resumen del ADR**: el resumen se construye una vez, de lecturas de estados que ya existen.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: interfaces de lectura del dueño.
- Prohibido: estadísticas nuevas o puntuación.
- Límite: —

## Criterios de aceptación
- [ ] CA-29: el resumen coincide con los estados de la simulación.
- [ ] CA-38: nacidos no cuenta fundadores, fallecidos sí, y fundadores + nacidos − fallecidos = 0.
- [ ] CA-26: último colono y gestante o hijo en el mismo paso: una sola extinción, el hijo no se crea y el último es el de menor identificador.
- [ ] Determinismo: mismo resumen con la misma semilla.
- [ ] Rendimiento: una vez por partida.

## Notas de implementación
- La creación del hijo y las muertes son de ciclo de vida.
- (2026-12-08) Esta historia **no** es el orquestador de la creación. Lo que ciclo-de-vida 007 le atribuye («un rechazo hace fallar la creación entera» y leer el id del fundador con `Outcomes.TryGet` tras `ApplyPending`) es de la historia 004.

## Fuera de alcance
- Pantalla del resumen.

## Archivos
- src/Simulation/GameStatus/SummaryBuilder.cs
- src/Simulation/GameStatus/ILifeCycleSummarySource.cs
- tests/Simulation.Tests/Partida/GameSummaryTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde; `/soak-test`.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: épica de ciclo de vida; production/stories/estado-de-la-partida/historia-007-fin-por-extincion.md
- Desbloquea: pantalla de final

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

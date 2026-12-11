# Historia 006: Resumen del final como dato y su guardado

> **Épica**: estado-de-la-partida (`production/epics/estado-de-la-partida.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r1-estado
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: 2026-12-11

## Contexto
**Especificación**: `docs/10-sistemas/partida/inicio-y-fin/especificacion.md` (estado: aprobado), reglas 12 y 13; caso 12
**Pruebas**: `docs/10-sistemas/partida/inicio-y-fin/pruebas.md`, CA-30 (parte de estado)
**Requisitos**: TR-guardado-005, TR-partida-004
**ADR**: ADR-0012 — Guardado y carga (D1, D4, aprobado); ADR-0010 (D11, aprobado)
**Resumen del ADR**: el estado Terminada y su resumen se exportan como los demás; el resumen es un objeto inmutable construido una vez.
**Versión del ADR**: 2026-12-02
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: exportar → importar → mismo hash.
- Prohibido: recalcular el resumen al cargar.
- Límite: —

## Criterios de aceptación
- [ ] CA-30 (estado): GIVEN una partida Terminada exportada WHEN se importa THEN es Terminada con el mismo resumen.
- [ ] CA-EST006-2: el resumen contiene semilla, tamaño, fecha de extinción, días vividos, máxima población, nacidos, fallecidos y último colono con su edad; sin puntuación.
- [ ] CA-EST006-3: cuentas negativas, nombre vacío o resumen en un estado no Terminada al importar lanzan `InvalidDataException`; `default` del resumen no es válido (confirmado por el usuario, 2026-12-05).
- [ ] Determinismo: entra en el hash.
- [ ] Rendimiento: sin impacto.

## Notas de implementación
- Los datos llegan de un productor falso: los reales son de ciclo de vida (historia 008). La marca en la cabecera es de guardado-y-carga 013.

## Fuera de alcance
- Panel de final.

## Archivos
- src/Simulation/GameStatus/GameSummary.cs
- src/Simulation/GameStatus/GameStateMachine.cs
- tests/Simulation.Tests/Partida/FinishedGameStateTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Partida/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~Partida"` (2026-12-11), con solo las firmas: 37 fallan y 16 pasan (los de la 001 que no tocan Terminada). Fallan `FinishedGameStateTests` y los casos de Terminada de la 001 con `System.NotImplementedException` en `Summary`/`TryFinish` o con la aserción del criterio.
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/estado-de-la-partida/historia-001-maquina-de-estados.md
- Desbloquea: historias 007 y 008; guardado-y-carga 013

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

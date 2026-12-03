# Historia 004: Orquestador de la creación: pasos en orden fijo y entrega en pausa

> **Épica**: estado-de-la-partida (`production/epics/estado-de-la-partida.md`)
> **Estado**: Bloqueada — TR-partida-002 sin ADR (el usuario decide entre un ADR corto y una nota en un ADR aprobado)
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/estado-de-la-partida-004-orquestador-de-la-creacion
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/partida/inicio-y-fin/especificacion.md` (estado: aprobado), reglas 4 y 9
**Pruebas**: `docs/10-sistemas/partida/inicio-y-fin/pruebas.md`, CA-04, CA-07, CA-09
**Requisitos**: TR-partida-002
**ADR**: N/A — sin ADR (bloqueo); afectan ADR-0002 y ADR-0003 (aprobados)
**Resumen del ADR**: N/A
**Versión del ADR**: N/A
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: determinista, sin reloj ni azar externo.
- Prohibido: la creación escribe estado ajeno.
- Límite: —

## Criterios de aceptación
- [ ] CA-07: GIVEN pasos falsos WHEN la creación termina THEN el orden es validación, generación, asentamiento (tiempo Detenido), campamento, fundadores, tiempo En pausa; velocidad 1x.
- [ ] CA-09: la fecha es año 1, primavera, día 1, `hora_inicio_h`, contador 0 y En pausa.
- [ ] CA-04: test de arquitectura: la creación no usa `DateTime` ni `Random`.
- [ ] CA-EST004-4: misma semilla, tamaño y datos dan la misma secuencia y hash.
- [ ] Determinismo: es objeto de la historia.
- [ ] Rendimiento: a fijar con los pasos reales.

## Notas de implementación
- Cada paso es una interfaz inyectada; los reales llegan con sus épicas.

## Fuera de alcance
- Campamento, existencias y fundadores (reglas 5 a 9).

## Archivos
- src/Simulation/GameStatus/ICreationStep.cs
- src/Simulation/GameStatus/CreationOrchestrator.cs
- tests/Simulation.Tests/Partida/CreationOrderTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde; `/soak-test`.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: decisión sobre TR-partida-002; production/stories/estado-de-la-partida/historia-002-entradas-de-la-creacion.md
- Desbloquea: historia 005

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

# Historia 025: La velocidad no cambia el resultado

> **Épica**: ciclo-de-vida (`production/epics/ciclo-de-vida.md`)
> **Estado**: Lista
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: historia/ciclo-de-vida-025-invariancia-y-semillas
> **Versión del manifiesto**: 2026-12-06b
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/colonos/ciclo-de-vida/especificacion.md` (estado: aprobado), regla 10, caso 12
**Pruebas**: `docs/10-sistemas/colonos/ciclo-de-vida/pruebas.md`, CA-53, CA-54
**Requisitos**: TR-ciclo-001, TR-ciclo-005
**ADR**: ADR-0002 — Bucle, fases, orden y hash (estado: aprobado); ADR-0005 (estado: aprobado)
**Resumen del ADR**: el resultado no depende de la velocidad, las pausas ni el número de hilos; el hash por sistema es el mismo en cualquier ejecución con las mismas entradas.
**Versión del ADR**: ADR-0002 2026-12-01 · ADR-0005 2026-11-30
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: misma semilla y `data/`, mismos muertos, nacimientos y parejas con 1x, 5x y 50x y pausas aleatorias; semillas distintas, listas distintas.
- Prohibido: leer reloj real, fps o velocidad dentro de un paso.
- Límite: sin impacto de rendimiento.

## Criterios de aceptación
- [ ] CA-53: GIVEN dos cohortes con la misma semilla y `data/` WHEN se simulan a 1x, 5x y 50x con pausas aleatorias THEN la lista de muertes (colono, día, causa), nacimientos y parejas es idéntica y el hash coincide.
- [ ] CA-54: GIVEN dos partidas con semillas distintas THEN las listas de muertes difieren; con la misma, dos ejecuciones son idénticas.
- [ ] Determinismo: doble ejecución con hash igual del estado de este sistema.

## Notas de implementación
- Usa el ejecutor en línea del bucle (bucle-y-hash 011) y los pasos diarios completos de 010, 013, 015 y 016; el planificador de velocidades es de Presentation: el test lo simula con el reloj de pasos de bucle-y-hash 022.

## Fuera de alcance
- El soak de siglos (026).

## Archivos
- tests/Simulation.Tests/Settlers/Lifecycle/LifecycleSpeedInvarianceTests.cs
- tests/Simulation.Tests/Settlers/Lifecycle/LifecycleHarness.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 010, 013, 015, 016, 017; `production/stories/bucle-y-hash/historia-022-la-velocidad-no-cambia-el-resultado.md`
- Desbloquea: 026

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

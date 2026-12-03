# Historia 008: Supercubierta de una polilínea y huella de un camino en celdas

> **Épica**: geometria-compartida (`production/epics/geometria-compartida.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: historia/geometria-compartida-008-supercubierta-y-huella-de-camino
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (estado: aprobado), celdas del camino
**Pruebas**: criterios de ADR-0016 (D4, D5; validación 1 y 3)
**Requisitos**: TR-trazado-009
**ADR**: ADR-0016 — Geometría compartida (estado: aprobado), D4, D5
**Resumen del ADR**: las celdas que atraviesa una polilínea salen de un recorrido entero «supercubierta» en orden de avance; la huella de un camino es la unión de los centros dentro de sus polígonos y las celdas del eje.
**Versión del ADR**: 2026-12-02
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: `GridResolve`.
- Prohibido: `float`.
- Límite: —

## Criterios de aceptación
- [ ] CA-GEO008-1: GIVEN un segmento que pasa exactamente por una esquina THEN la supercubierta incluye las celdas que toca, en orden de avance.
- [ ] CA-GEO008-2: invertir la polilínea da el mismo conjunto en orden inverso; sin repetidas en vértices intermedios.
- [ ] CA-GEO008-3: GIVEN un sendero de 1,5 m sobre celdas de 2 m en cualquier ángulo (semilla) THEN su huella no tiene huecos (4 u 8 vecinas a lo largo del eje).
- [ ] CA-GEO008-4: polilínea de un punto: su celda; vacía: `ArgumentException`.
- [ ] Determinismo: huella en orden de índice de celda.
- [ ] Rendimiento: lineal en la longitud.

## Notas de implementación
- Qué cuenta como «celda del camino» lo define caminos: aquí solo la función.

## Fuera de alcance
- Ocupación como estado: épica de caminos.

## Archivos
- src/Simulation/Geometry/GridResolve.cs
- src/Simulation/Geometry/PathFootprint.cs
- tests/Simulation.Tests/Geometria/PolylineCellsTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Geometria/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/geometria-compartida/historia-007-celdas-de-una-forma-e1.md
- Desbloquea: evaluador de caminos (épica de caminos)

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

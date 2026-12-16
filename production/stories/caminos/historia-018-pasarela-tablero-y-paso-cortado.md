# Historia 018: Pasarela: tablero y paso cortado

> **Épica**: caminos (`production/epics/caminos.md`)
> **Estado**: Lista
> **Capa**: Funcionalidad
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/caminos-018-pasarela-cortada
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-12

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Roads/`).
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobado), reglas 8, 9 y estados
**Pruebas**: `pruebas.md` (en borrador), CA-37, CA-38, CA-38b, CA-39b, CA-39e, CA-79
**Requisitos**: TR-cam-005
**ADR**: ADR-0014 — Rutas (aprobado), D4
**Resumen del ADR**: nodos de tablero en capa dispersa; solo conectan con el suelo en los extremos.
**Versión del ADR**: 2026-12-07
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: umbrales en milímetros enteros.
- Prohibido: que hidrología tenga estado del tablero.
- Límite: proporcional a las pasarelas.

## Criterios de aceptación
- [ ] CA-37, 38 y 38b: Cortado cuando el agua pasa de la cota más baja del tablero; vuelve con `histeresis_agua_m`.
- [ ] CA-39b: terminar la obra con el agua encima pasa a Cortado en el mismo paso.
- [ ] CA-39e: no hay paso lateral entre el tablero y el suelo.
- [ ] CA-79: una pasarela En reemplazo se corta y se reabre con el agua sin salir de En reemplazo.

## Notas de implementación
- La cota del agua bajo el tablero llega por un puerto (doble de hidrología).
- `FootbridgeCutProcess` es un proceso de la fase 2 (antes del rescate): declara su `ProcessDeclaration`; su registro en la lista real es de ADR-0029.

## Fuera de alcance
- El colono que ya está dentro (CA-39a, c, d: rutas).

## Archivos
- src/Simulation/Roads/FootbridgeDeck.cs
- src/Simulation/Roads/FootbridgeCutProcess.cs
- src/Simulation/Roads/RouteGrid.cs
- tests/Simulation.Tests/Roads/FootbridgeCutTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit antes que la implementación; /soak-test cuando haya línea base.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/caminos/historia-016-rejilla-de-rutas.md; historia-017-pasarela-validacion.md; historia-024-pasarela-geometria-del-tablero-y-pilares.md; 029a y 029b (comparten `RouteGrid.cs`: el tablero en la rejilla y en las zonas va antes)
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

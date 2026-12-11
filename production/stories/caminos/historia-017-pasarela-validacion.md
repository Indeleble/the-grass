# Historia 017: Pasarela: validación del plano

> **Épica**: caminos (`production/epics/caminos.md`)
> **Estado**: Lista
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/caminos-017-pasarela-plano
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-11

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Roads/`).
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobado), regla 9
**Pruebas**: `pruebas.md` (en borrador), CA-35, CA-40, CA-40c, CA-40d, CA-40g, CA-40i, CA-52
**Requisitos**: TR-cam-005
**ADR**: ADR-0016 (aprobado), D10 (pilares)
**Resumen del ADR**: pilares y tablero con la geometría compartida.
**Versión del ADR**: 2026-12-02
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: validar orografía, no el agua del momento.
- Prohibido: avisos predictivos.
- Límite: sin impacto esperado.

## Criterios de aceptación
- [ ] CA-40: sin largo máximo; altura de pilares 0–8 m; tablero inclinado de 1,91°.
- [ ] CA-40g y CA-40i: 15,00° sí y 15,01° no; el límite del jugador ajusta la cota; pilar de 8,01 m no.
- [ ] CA-40c y CA-40d: no se une un camino sobre el tablero.
- [ ] CA-35 y CA-52: construibles sin avisos.

## Notas de implementación
- La madera y las horas salen de la historia 009.

## Fuera de alcance
- 018: el estado de la pasarela.

## Archivos
- src/Simulation/Roads/FootbridgePlan.cs
- src/Simulation/Roads/RoadPlanEvaluator.cs
- tests/Simulation.Tests/Roads/FootbridgePlanTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/caminos/historia-007-rasante-fija-y-ajustes-de-altura.md; historia-009-trabajo-madera-y-plantas.md
- Desbloquea: historia 018 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

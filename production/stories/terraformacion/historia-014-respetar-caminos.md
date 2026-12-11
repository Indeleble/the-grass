# Historia 014: Terraformación y caminos

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Lista (permisos de la historia 001 y de caminos)
> **Capa**: Funcionalidad
> **Tipo**: Integración
> **Estimación**: L
> **Rama**: historia/terraformacion-014-respetar-caminos
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-11

## Contexto
**Condición previa**: permisos de la historia 001 y `src/Simulation/Roads/` (épica de caminos).
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), reglas 8 y 11; `docs/10-sistemas/logistica/caminos/especificacion.md`, regla 12
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-17c, CA-17d, CA-17e, CA-32, CA-50a, CA-50c, CA-50e, CA-50f
**Requisitos**: TR-terra-006
**ADR**: ADR-0016 (estado: aprobado); ADR-0003 (estado: aprobado)
**Resumen del ADR**: la huella del camino se lee de la red; la obra nunca escribe el estado de caminos, le envía comandos.
**Versión del ADR**: ver cabecera de cada ADR
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: un sistema no escribe el estado de otro.
- Prohibido: borrar un camino pedido por el propio camino.
- Límite: ninguno.

## Criterios de aceptación
- [ ] CA-17c, CA-32: con «respetar caminos», la franja no cambia y el talud queda dentro del área.
- [ ] CA-17d: sin ella, se borra solo lo pisado y el camino se parte.
- [ ] CA-17e: el encargo de un camino de rasante fija conserva sus tramos.
- [ ] CA-50a, CA-50c, CA-50e, CA-50f: solapes que no cuentan.

## Fuera de alcance
- Pasarelas y bloqueo de tramos (caminos 018).

## Archivos
- src/Simulation/World/Terraforming/RoadConstraints.cs
- src/Simulation/World/Terraforming/WorkOrderValidation.cs
- src/Simulation/World/Terraforming/TargetSurface.cs
- tests/Simulation.Tests/World/Terraforming/RoadConstraintsTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit con red y rejilla reales, escrito antes y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/terraformacion/historia-007-confirmar-y-validez.md y production/stories/caminos/historia-011-editar-y-desmantelar.md
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

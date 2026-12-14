# Historia 014a-3: Nodos compartidos

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Lista (permisos de la historia 001; tras 014a-1)
> **Capa**: Funcionalidad
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/terraformacion-014a-3-nodos-compartidos
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-14

## Contexto
**Condición previa**: permisos de la historia 001. No toca `src/Simulation/Roads/`.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), regla 9 y casos límite del solape; `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobado), regla 6
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-78
**Requisitos**: TR-terra-006
**ADR**: ADR-0016 (estado: aprobado); ADR-0003 (estado: aprobado)
**Resumen del ADR**: el evaluador es puro; caminos entrega los nodos compartidos por el puerto de terraformación.
**Versión del ADR**: ver cabecera de cada ADR
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: un sistema no escribe el estado de otro.
- Prohibido: referenciar tipos de `TheGrass.Simulation.Roads` desde `World/Terraforming`.
- Límite: proporcional a las celdas de la huella.

## Criterios de aceptación
- [ ] CA-78: dentro de un nodo compartido los encargos de los dos caminos no solapan y ninguno quita el apoyo al otro; fuera del nodo, sí solapan.

## Notas de implementación
- Tercera parte de la antigua 014a (decisión D67). Es el lado de terraformación de CA-67 de caminos.

## Fuera de alcance
- Obras ajenas sobre caminos (014b y épica de caminos).

## Archivos
- src/Simulation/World/Terraforming/RoadWorkOrders.cs
- src/Simulation/World/Terraforming/WorkOrders.cs
- src/Simulation/World/Terraforming/WorkOrderValidation.cs
- src/Simulation/World/Terraforming/WallSupport.cs
- tests/Simulation.Tests/World/Terraforming/SharedNodeTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit con rejilla real y doble de caminos, escrito antes y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/terraformacion/historia-014a-1-puerto-lector-y-grupo-del-camino.md y production/stories/terraformacion/historia-012-2-muro-terminado-y-talud.md
- Desbloquea: las historias de caminos de obras ajenas (CA-67)
- Conflictos: comparte `RoadWorkOrders.cs` y `WorkOrderValidation.cs` con 014a-2; no a la vez.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

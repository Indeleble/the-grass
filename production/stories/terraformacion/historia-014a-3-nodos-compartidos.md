# Historia 014a-3: Nodos compartidos

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Hecha (2026-12-16)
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
- [x] CA-78: dentro de un nodo compartido los encargos de los dos caminos no solapan y ninguno quita el apoyo al otro; fuera del nodo, sí solapan.

## Notas de implementación
- Tercera parte de la antigua 014a (decisión D67). Es el lado de terraformación de CA-67 de caminos.

## Fuera de alcance
- Obras ajenas sobre caminos (014b y épica de caminos).

## Archivos
- src/Simulation/World/Terraforming/RoadWorkOrders.cs
- src/Simulation/World/Terraforming/WorkOrders.cs
- src/Simulation/World/Terraforming/WorkOrders.Roads.cs (refactor: deuda 1 de la 014a-1)
- src/Simulation/World/Terraforming/WorkOrderValidation.cs
- src/Simulation/World/Terraforming/WallSupport.cs
- tests/Simulation.Tests/World/Terraforming/SharedNodeTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit con rejilla real y doble de caminos, escrito antes y en verde.
**Fallo inicial** (lo rellena /dev-story): con firmas vacías, `SharedNodeTests` 7 en rojo y 6 en verde: solape dentro del nodo, muros propios o del nodo que bloqueaban y el hash sin nodos.
**Verde final** (lo rellena /dev-story): rápidas en verde (Presentation 1303, Simulation 7488); Terraforming y Architecture completas, 855; `dotnet format --verify-no-changes` limpio.

## Decisiones de implementación
- Caminos entrega en el puerto las celdas de cada nodo del tramo (`RoadNodeCells`: las de `ancho_max_m` / 2 o menos); terraformación no calcula geometría de caminos. Son estado del encargo y entran en el hash.
- Dos encargos de grupos distintos van juntos en una celda solo si los dos la tienen como celda del mismo nodo.
- Los muros terminados del mismo camino tampoco bloquean (terraformación, regla 9); faltaba desde la 014a-1.
- `[PREGUNTA: aplicada la recomendada]` «Cada celda compartida es del encargo de menor identificador» se aplica como en la 014a-1: ceden los taludes del encargo posterior; su área dibujada es suya, salvo la cota que ya planea otro.

## Revisión de código
Fecha: 2026-12-14 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `World/Terraforming` (5) y `SharedNodeTests.cs`
1. Terraformación no comprueba las celdas de nodo que recibe — Consecuencia: un nodo mal calculado permitiría solapes o quitaría apoyos — Propuesta: deuda (disparador: caminos 010, test del radio `ancho_max_m` / 2).

## Dependencias
- Depende de: production/stories/terraformacion/historia-014a-1-puerto-lector-y-grupo-del-camino.md y production/stories/terraformacion/historia-012-2-muro-terminado-y-talud.md
- Desbloquea: las historias de caminos de obras ajenas (CA-67)
- Conflictos: comparte `RoadWorkOrders.cs` y `WorkOrderValidation.cs` con 014a-2; no a la vez.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)

# Historia 014a: Encargos de un camino

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Bloqueada (comprobación del 2026-12-14: pasa de 6 archivos; ver «Comprobación previa»)
> **Capa**: Funcionalidad
> **Tipo**: Integración
> **Estimación**: L
> **Rama**: historia/terraformacion-014a-encargos-de-un-camino
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-12

## Contexto
**Condición previa**: permisos de la historia 001. No toca `src/Simulation/Roads/`.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), reglas 3, 4, 8 (plataforma de una unión) y 11 (excepciones de solape); `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobado), reglas 6 y 12
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-17e, CA-50a, CA-50b, CA-50c, CA-50e, CA-50f, CA-78, CA-96
**Requisitos**: TR-terra-006
**ADR**: ADR-0016 (estado: aprobado), D8 (lectores); ADR-0003 (estado: aprobado); ADR-0008 (estado: aprobado); ADR-0029 — raíz de composición (**sin escribir**)
**Resumen del ADR**: terraformación lee las huellas y rasantes de caminos por una interfaz de solo lectura; nunca escribe el estado de caminos.
**Versión del ADR**: ver cabecera de cada ADR
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: un sistema no escribe el estado de otro; dependencia hacia una abstracción.
- Prohibido: referenciar tipos de `TheGrass.Simulation.Roads` desde `World/Terraforming`.
- Límite: proporcional a las celdas de la huella.

## Criterios de aceptación
- [ ] **Puerto de encargos de un camino.** Terraformación ofrece la operación que usa caminos 010 para pedir el encargo de un tramo: grupo del camino, superficie objetivo (rasante del tramo y plataforma de sus uniones) y nodos compartidos. Se valida con la misma validación de la 007 y crea el encargo en el mismo comando que lo pide (atómico).
- [ ] **Lector de caminos.** `IRoadFootprintReader` (huella, franja, rasante prevista y estado de cada tramo, grupo y nodos) es de solo lectura; los tests usan un doble.
- [ ] CA-17e: el encargo que pide un camino de rasante fija, al ejecutarse, deja todos sus tramos.
- [ ] CA-50a: dos tramos vecinos del mismo camino cuyos taludes comparten celdas no solapan; un encargo ajeno, sí.
- [ ] CA-50b: entre encargos del mismo camino la tierra del corte va al relleno sin pasar por un acopio.
- [ ] CA-50c, CA-50e y CA-50f: el talud contra un camino sin empezar o en obra se calcula con su rasante prevista; un encargo ajeno sin «respetar caminos» que comparte celdas fuera de la franja no solapa y esas celdas toman su altura; lo mismo con la obra nueva de un tramo En reemplazo.
- [ ] CA-78: dentro de un nodo compartido los encargos de los dos caminos no solapan y ninguno quita el apoyo al otro; fuera del nodo, sí solapan.
- [ ] CA-96: la plataforma de una unión en ladera de 10° es horizontal de lado y baja 10° en el sentido de la ladera; su corte y su relleno frente al terreno son los del criterio.

## Notas de implementación
- Parte de la antigua historia 014 (partida el 2026-12-12 para romper el ciclo caminos 010 → terraformación 014 → caminos 011 → caminos 010). La otra parte es la 014b.
- `[PREGUNTA: aplicada la recomendada]` Antes de los acopios y las reservas (010 y 011), un relleno del grupo que no cubre su propia tierra queda «esperando tierra» (regla 4), no se rechaza. Es el alcance mínimo para que caminos 010 funcione.
- La implementación real de `IRoadFootprintReader` sobre la red la hace caminos (010) y la conecta la raíz de composición (ADR-0029).

## Comprobación previa (2026-12-14, contra `main`)
Dependencias 007, 008 y 009 hechas. No está lista:
- **Más de 6 archivos.** Además de los 5 de «Archivos»: el grupo y los nodos del camino son estado del encargo (`WorkOrders.cs`); la tierra del grupo sale de `CommittedEarth.cs`, que hoy agrupa por encargo (`GroupOf`). Van al menos 7.
- **CA-50c y CA-50f piden «respetar caminos»**, que «Fuera de alcance» deja a la 014b y que `ConfirmWorkOrderCommand` no tiene (comando, codec, handler y `Batters.cs`: 3 o 4 archivos más).
- CA-50e pide revalidar el encargo del camino al terminar el ajeno, que se solapa con la historia 025.
- `[PREGUNTA]` Partir propuesta: (1) puerto, lector y grupo del camino (CA-17e, CA-50a, CA-50b), que basta para empezar caminos 010; (2) plataforma de la unión (CA-96); (3) nodos compartidos (CA-78); CA-50c, CA-50e y CA-50f pasan a la 014b.

## Fuera de alcance
- «Respetar caminos» y borrar lo pisado (014b). Muros automáticos del camino (012). Pasarelas bajo obras ajenas (014b).

## Archivos
- src/Simulation/World/Terraforming/RoadWorkOrders.cs
- src/Simulation/World/Terraforming/IRoadFootprintReader.cs
- src/Simulation/World/Terraforming/JunctionPlatform.cs
- src/Simulation/World/Terraforming/WorkOrderValidation.cs
- src/Simulation/World/Terraforming/TargetSurface.cs
- tests/Simulation.Tests/World/Terraforming/RoadWorkOrderTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit con rejilla real y doble de caminos, escrito antes y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/terraformacion/historia-007-confirmar-y-validez.md, production/stories/terraformacion/historia-008-aplicar-tramo-en-validacion.md y production/stories/terraformacion/historia-009-balance-de-tierra.md
- Desbloquea: production/stories/caminos/historia-010-confirmar-y-construir.md; historias 014b y 025 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

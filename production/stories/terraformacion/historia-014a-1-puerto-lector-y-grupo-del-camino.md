# Historia 014a-1: Puerto, lector y grupo del camino

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Funcionalidad
> **Tipo**: Integración
> **Estimación**: L
> **Rama**: historia/terraformacion-014a-1-puerto-del-camino
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-14

## Contexto
**Condición previa**: permisos de la historia 001. No toca `src/Simulation/Roads/`.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), reglas 3, 4 y 11 (excepciones de solape); `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobado), reglas 6 y 12
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-17e, CA-50a, CA-50b
**Requisitos**: TR-terra-006
**ADR**: ADR-0016 (estado: aprobado), D8 (lectores); ADR-0003 (estado: aprobado); ADR-0008 (estado: aprobado); ADR-0029 — raíz de composición (estado: aprobado)
**Resumen del ADR**: terraformación lee las huellas y rasantes de caminos por una interfaz de solo lectura; nunca escribe el estado de caminos.
**Versión del ADR**: ver cabecera de cada ADR
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: un sistema no escribe el estado de otro; dependencia hacia una abstracción.
- Prohibido: referenciar tipos de `TheGrass.Simulation.Roads` desde `World/Terraforming`.
- Límite: proporcional a las celdas de la huella.

## Criterios de aceptación
- [x] **Puerto de encargos de un camino.** Terraformación ofrece la operación que usa caminos 010 para pedir el encargo de un tramo: grupo del camino y superficie objetivo (la plataforma de sus uniones llega en la 014a-2 y los nodos compartidos en la 014a-3). Se valida con la misma validación de la 007 y crea el encargo en el mismo comando que lo pide (atómico).
- [x] **Lector de caminos.** `IRoadFootprintReader` (huella, franja, rasante prevista y estado de cada tramo, grupo y nodos) es de solo lectura; los tests usan un doble.
- [x] CA-17e: el encargo que pide un camino de rasante fija, al ejecutarse, deja todos sus tramos.
- [x] CA-50a: dos tramos vecinos del mismo camino cuyos taludes comparten celdas no solapan; un encargo ajeno, sí.
- [x] CA-50b: entre encargos del mismo camino la tierra del corte va al relleno sin pasar por un acopio.

## Notas de implementación
- Primera parte de la antigua 014a (partida el 2026-12-14, decisión D67). Las otras: 014a-2 (plataforma de la unión) y 014a-3 (nodos compartidos). CA-50c, CA-50e y CA-50f pasaron a la 014b.
- El grupo del camino es estado del encargo (entra en el hash). El solape se comprueba contra todos los encargos sin terminar de la celda, no solo contra el primero.
- Tierra y piedra comprometidas (implementadas por 011b y 012-3) agrupan hoy por encargo (`CommittedEarth.GroupOf`): pasan a agrupar por grupo del camino, también al liberar y al soltar la tierra de rellenos atascados.
- `[PREGUNTA: aplicada la recomendada]` Un relleno del grupo que aún no tiene su tierra queda «esperando tierra» (regla 4), no se rechaza.
- El puerto pasa siempre la huella a `WorkOrders.Create` (un encargo sin huella no bloquearía solapes; aviso de la revisión de la 007).
- La implementación real de `IRoadFootprintReader` sobre la red la hace caminos (010) y la conecta la raíz de composición (ADR-0029).

## Comprobación previa (2026-12-14, contra `main`)
- Dependencias 007, 008 y 009 hechas; 010 y 011 (acopios y reservas) también.
- Son 6 archivos de `src/`, sin margen: el lector se declara en `RoadWorkOrders.cs`. Un séptimo (por ejemplo, separar `IRoadFootprintReader.cs`) obliga a parar y consultar.
- `ApplySegmentHandler.cs` y `ReserveEarth.cs` entran porque llaman a `GroupOf` solo con el encargo.
- CA-50b no necesita obras: el test ejecuta los tramos en orden (doble de obras). La cancelación se prueba con la transición de estado; la historia 015 no hace falta.

## Fuera de alcance
- Plataforma de la unión (014a-2) y nodos compartidos (014a-3). «Respetar caminos», taludes contra un camino y borrar lo pisado (014b). Muros automáticos del camino (012). Pasarelas bajo obras ajenas (014b).

## Archivos
- src/Simulation/World/Terraforming/RoadWorkOrders.cs
- src/Simulation/World/Terraforming/WorkOrders.cs
- src/Simulation/World/Terraforming/CommittedEarth.cs
- src/Simulation/World/Terraforming/WorkOrderValidation.cs
- src/Simulation/World/Terraforming/ApplySegmentHandler.cs
- src/Simulation/World/Terraforming/ReserveEarth.cs
- tests/Simulation.Tests/World/Terraforming/RoadWorkOrderTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit con rejilla real y doble de caminos, escrito antes y en verde.
**Fallo inicial** (lo rellena /dev-story): el test (commit anterior al de la implementación) no compilaba: faltaban `RoadGroupId`, `IRoadWorkOrders`, `RoadWorkOrders`, `IRoadFootprintReader` y `RoadSegmentFootprint`. Con ellos y la regla «cada celda compartida es del tramo anterior», CA-17e fallaba: dos celdas del segundo tramo no llegaban a su rasante.
**Verde final** (lo rellena /dev-story): rápidas en verde (Presentation 1303, Simulation 7435); Terraforming y Architecture completas, 875; `RoadWorkOrderTests`, 19; `dotnet format --verify-no-changes` limpio.

## Decisiones de implementación
- `[PREGUNTA: aplicada la recomendada]` Celdas compartidas entre tramos del mismo camino: los taludes del tramo nuevo ceden ante el anterior; su área dibujada es suya (si no, no llega a su rasante), salvo la cota que otro ya planea igual. Si dos áreas piden cotas distintas en una celda, manda la última que se ejecute.
- «Sin pasar por un acopio» (CA-50b) se cumple como dentro de un mismo encargo: la tierra del corte entra en un acopio ya comprometida con el grupo y nunca queda libre.
- El grupo de los encargos de camino usa la mitad alta de `CommitGroupId` para no coincidir con los identificadores de encargo.

## Revisión de código
Fecha: 2026-12-14 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `World/Terraforming` (6) y `RoadWorkOrderTests.cs`
1. `WorkOrders` pasa de 300 líneas — Consecuencia: cuesta más de leer y crecerá con 014a-3 y 015 — Propuesta: deuda (disparador: 014a-3, sacar las consultas de solape y grupo).
2. Cancelar un tramo no suelta lo que los cortes de otros tramos guardan para sus rellenos hasta el siguiente relleno o corte del grupo — Consecuencia: tierra comprometida sin dueño si no queda ninguno — Propuesta: deuda (disparador: historia 015).
3. Un tramo cuyas celdas ya planea entero otro anterior queda Terminado al crearse, antes de que se mueva la tierra — Consecuencia: caminos podría hacer su superficie antes de tiempo — Propuesta: deuda (disparador: caminos 010, orden entre tramos).

## Dependencias
- Depende de: production/stories/terraformacion/historia-007-confirmar-y-validez.md, production/stories/terraformacion/historia-008-aplicar-tramo-en-validacion.md y production/stories/terraformacion/historia-009-balance-de-tierra.md
- Desbloquea: production/stories/caminos/historia-010-confirmar-y-construir.md; historias 014a-2, 014a-3, 014b y 025 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)

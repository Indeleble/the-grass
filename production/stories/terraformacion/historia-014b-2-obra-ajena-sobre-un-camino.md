# Historia 014b-2: Una obra ajena sobre un camino: solape, quién manda y borrar lo pisado

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Bloqueada (espera a la 014b-1)
> **Capa**: Funcionalidad
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/terraformacion-014b-2-obra-ajena-sobre-un-camino
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-16

## Contexto
Parte de la historia 014b (ver [índice](historia-014b-respetar-caminos-y-borrar-lo-pisado.md)).
**Condición previa**: permisos de la historia 001. No toca `src/Simulation/Roads/`: el lado de caminos es un doble del puerto.
**Especificación**: [terraformación](../../../docs/10-sistemas/mundo/terraformacion/especificacion.md) (estado: aprobado), regla 11 (sobre un camino); [caminos](../../../docs/10-sistemas/logistica/caminos/especificacion.md) (estado: aprobado), regla 12
**Pruebas**: [pruebas.md](../../../docs/10-sistemas/mundo/terraformacion/pruebas.md) (estado: borrador): CA-17d, CA-50c (celdas compartidas), CA-50e, CA-50f
**Requisitos**: TR-terra-006
**ADR**: [ADR-0003](../../../docs/40-decisiones/adr-0003-comandos.md) (estado: aprobado); [ADR-0016](../../../docs/40-decisiones/adr-0016-geometria-compartida.md) (estado: aprobado), D8; [ADR-0029](../../../docs/40-decisiones/adr-0029-raiz-de-composicion-de-la-partida.md) (estado: aprobado)
**Resumen del ADR**: la obra nunca escribe el estado de caminos: le dice por un puerto qué ha pisado, dentro del mismo comando, y caminos parte o borra.
**Versión del ADR**: la vigente al empezar
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: un sistema no escribe el estado de otro; orden estable de celdas.
- Prohibido: borrar un camino pedido por el propio camino.
- Límite: proporcional a las celdas del tramo que se aplica.

## Criterios de aceptación
- [ ] **Sin solape (CA-50c, CA-50e, CA-50f).** Un encargo ajeno que comparte celdas con la huella de un encargo de camino sin terminar es construible. Casos: camino sin empezar con «respetar caminos» y sin ella; camino en obra; obra nueva de un tramo En reemplazo (lector doble en `Replacing`), con la opción y sin ella. Dos encargos ajenos que comparten una celda siguen solapando, y un encargo de camino nuevo sobre uno ajeno sin terminar, también.
- [ ] **Un encargo de camino en Cerrando sí solapa** con un encargo ajeno.
- [ ] **Manda el ajeno (CA-50c, CA-50e).** Fuera de la franja, las celdas compartidas acaban a la altura del encargo ajeno en los dos órdenes de ejecución: si el tramo ajeno termina antes que el del camino y si termina después. El tramo del camino termina igual, sin tocar esas celdas.
- [ ] **Un ajeno cancelado sin empezar no se queda con nada**: el encargo del camino deja esas celdas a su rasante.
- [ ] **Queda para revalidar (CA-50e).** En el paso en que termina el encargo ajeno, el encargo del camino sigue sin terminar y con esas celdas en su huella, que es lo que lee la revalidación de la 025. La revalidación misma no se implementa aquí.
- [ ] **Borrar lo pisado (CA-17d).** Sin la opción, al aplicarse el tramo que cambia celdas de la franja de un camino (no pasarela), el puerto recibe una sola llamada con exactamente las celdas de franja que ese tramo ha cambiado, en orden de celda. Antes de terminar ese tramo no recibe nada, y ningún acopio gana material por el camino borrado.
- [ ] **Nada que avisar.** El puerto no recibe nada con «respetar caminos», con un tramo del encargo de un camino ni con un tramo que solo toca la huella del camino fuera de su franja.

## Notas de implementación
- «Sin terminar» incluye Bloqueado; Cerrando, no: la regla 11 habla del encargo de un camino sin empezar o en obra, o de la obra nueva de un tramo En reemplazo. `[PREGUNTA: aplicada la recomendada]` un encargo de camino Bloqueado cuenta como el estado del que venía (no solapa); uno en Cerrando solapa.
- `[PREGUNTA: aplicada la recomendada]` «Manda el ajeno» se resuelve al aplicar: un tramo de camino se salta las celdas fuera de su franja que un encargo ajeno posterior tiene en su huella sin terminar o ya ha cambiado en un tramo terminado. No se recortan los tramos del camino al confirmar el ajeno, porque cancelar el ajeno sin empezar tendría que devolvérselos.
- El puerto da solo celdas. Ensanchar lo borrado al ancho del camino, `separacion_nodos_min_m` y partir es de caminos (su regla 12).
- El puerto entra como parámetro opcional de `ApplySegmentHandler` (`null` = sin caminos). `ApplySegmentHandler` roza las 300 líneas: la detección va en una clase aparte.
- Los tramos de cierre no cambian: un camino ya es «pisada» para `ClosingSurroundings` (regla 12).

## Fuera de alcance
- Pasarelas (014b-3). Encargos nuevos de los restos y absorción de bordes (014b-4). Revalidación (025). El adaptador real del puerto en caminos y el montaje en la raíz.

## Archivos
- src/Simulation/World/Terraforming/IRoadOverrunPort.cs (nuevo)
- src/Simulation/World/Terraforming/RoadOverrun.cs (nuevo)
- src/Simulation/World/Terraforming/WorkOrders.Roads.cs
- src/Simulation/World/Terraforming/ApplySegmentHandler.cs
- src/Simulation/World/Terraforming/WorkOrderValidation.cs (solo si la excepción de solape no cabe en `WorkOrders.Roads.cs`)
- tests/Simulation.Tests/World/Terraforming/RoadOverrunTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit con rejilla real y dobles del lector y del puerto de caminos, escrito antes y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: [014b-1](historia-014b-1-respetar-caminos-franja-y-talud.md) (la opción y la franja). No espera a caminos 011.
- Desbloquea: [014b-3](historia-014b-3-pasarela-bajo-obra-ajena.md), [014b-4](historia-014b-4-restos-partidos-y-bordes-absorbidos.md)

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

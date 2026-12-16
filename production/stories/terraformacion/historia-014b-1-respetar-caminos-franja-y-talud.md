# Historia 014b-1: «Respetar caminos»: la opción, la franja y el talud contra el camino

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Lista (permisos de la historia 001)
> **Capa**: Funcionalidad
> **Tipo**: Integración
> **Estimación**: L
> **Rama**: historia/terraformacion-014b-1-respetar-caminos
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-16

## Contexto
Parte de la historia 014b (ver [índice](historia-014b-respetar-caminos-y-borrar-lo-pisado.md)).
**Condición previa**: permisos de la historia 001. No toca `src/Simulation/Roads/`.
**Especificación**: [terraformación](../../../docs/10-sistemas/mundo/terraformacion/especificacion.md) (estado: aprobado), reglas 8 (huella) y 11 («respetar caminos»); [caminos](../../../docs/10-sistemas/logistica/caminos/especificacion.md) (estado: aprobado), regla 12
**Pruebas**: [pruebas.md](../../../docs/10-sistemas/mundo/terraformacion/pruebas.md) (estado: borrador): CA-17c, CA-32, CA-50c (la parte del talud)
**Requisitos**: TR-terra-006
**ADR**: [ADR-0003](../../../docs/40-decisiones/adr-0003-comandos.md) (estado: aprobado); [ADR-0008](../../../docs/40-decisiones/adr-0008-rejilla-del-terreno.md) (estado: aprobado); [ADR-0016](../../../docs/40-decisiones/adr-0016-geometria-compartida.md) (estado: aprobado), D8
**Resumen del ADR**: terraformación lee franja, rasante prevista y estado de cada tramo por `IRoadFootprintReader`; el comando lleva la opción y su códec tiene versión.
**Versión del ADR**: la vigente al empezar
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: comando con códec versionado; dependencia hacia una abstracción.
- Prohibido: referenciar tipos de `TheGrass.Simulation.Roads` desde `World/Terraforming`.
- Límite: proporcional a las celdas de la huella.

## Criterios de aceptación
- [ ] **La opción.** `terraforming.confirm` lleva `RespectRoads` (versión 6 del comando), válida para todas las partes de un lote, y sobrevive a escribirse y leerse con su códec. Un comando de las versiones 1 a 5 se lee con la opción activada.
- [ ] **La franja no cambia (CA-17c).** Con la opción y un camino (doble) que atraviesa el área, ninguna celda de su franja está en la huella ni en ningún tramo; al ejecutar todos los tramos, su altura es la de antes y la obra se ha hecho a los dos lados.
- [ ] **Talud dentro (CA-32 y CA-17c).** El talud contra la franja queda dentro del área, del lado del encargo, en cada lado del camino (un caso de corte y uno de relleno): esas celdas no llegan a la altura objetivo y la huella no gana ninguna celda por el lado del camino.
- [ ] **Rasante prevista (CA-50c).** Contra un camino sin empezar y contra uno en obra (un caso cada uno), de rasante prevista R distinta del terreno actual, el ancho del talud es el de F4 calculado desde R, ± una celda. Contra uno construido se calcula desde el terreno actual.
- [ ] **El talud hacia fuera no pisa la franja.** Un talud exterior del encargo que alcanzaría la franja de un camino se detiene en ella.
- [ ] **Sin cambios sin caminos.** Sin lector, o con un lector sin tramos en el área, la evaluación da la misma huella y los mismos tramos con la opción activada que desactivada.

## Notas de implementación
- `WorkOrderValidation` recibe `IRoadFootprintReader` como parámetro opcional (`null` = sin caminos), como `ClearingOfStores` en la 016c-1: no hay que tocar a quien ya la construye ni cambia el hash de la partida.
- La cota de cada celda de la franja sale de `RoadSegmentFootprint.PlannedGrade` (sin empezar, en obra) o del terreno (construido). El lector ya expone todo lo necesario: no se cambia.
- Esta historia no cambia el solape: con un encargo de camino sin terminar en la celda sigue rechazándose (lo cambia la 014b-2). Los tests de CA-50c son de consulta, con el doble del lector y sin encargo de camino en `WorkOrders`.
- Las pasarelas entran en la 014b-3: aquí los dobles no llevan pasarelas.
- `[PREGUNTA: aplicada la recomendada]` Los comandos de versiones anteriores y el valor por defecto del parámetro nuevo son «respetar». La especificación solo dice que la herramienta la activa al abrirse; así ningún emisor que no conozca la opción borra un camino sin querer.

## Fuera de alcance
- Solape con encargos de camino, quién manda en las celdas compartidas y borrar lo pisado (014b-2). Pasarelas (014b-3). Restos partidos y absorción (014b-4).
- El lector real sobre la red (`RoadFootprints`, historia de caminos) y el control de la opción en la herramienta.

## Archivos
6 de `src/`, sin margen: un séptimo obliga a parar y consultar.
- src/Simulation/World/Terraforming/RoadConstraints.cs (nuevo)
- src/Simulation/World/Terraforming/TargetSurface.cs
- src/Simulation/World/Terraforming/WorkOrderValidation.cs
- src/Simulation/World/Terraforming/WorkOrderBatch.cs
- src/Simulation/World/Terraforming/ConfirmWorkOrder.cs
- src/Simulation/World/Terraforming/ConfirmWorkOrderCodec.cs
- tests/Simulation.Tests/World/Terraforming/RespectRoadsTests.cs (nuevo; y los tests existentes del códec)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit con rejilla real y doble de caminos, escrito antes y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: ninguna sin hacer. Implementadas: [014a-1](historia-014a-1-puerto-lector-y-grupo-del-camino.md) (lector) y [016c-2](historia-016c-2-el-cierre-usa-el-vaciado.md)
- Desbloquea: [014b-2](historia-014b-2-obra-ajena-sobre-un-camino.md)

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

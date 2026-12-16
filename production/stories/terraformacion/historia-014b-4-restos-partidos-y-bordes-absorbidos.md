# Historia 014b-4: Encargos de los restos de un camino y bordes absorbidos

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Bloqueada (espera a la 014b-2)
> **Capa**: Funcionalidad
> **Tipo**: Integración
> **Estimación**: L
> **Rama**: historia/terraformacion-014b-4-restos-partidos
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-16

## Contexto
Parte de la historia 014b (ver [índice](historia-014b-respetar-caminos-y-borrar-lo-pisado.md)).
**Condición previa**: permisos de la historia 001. No toca `src/Simulation/Roads/`: quien pide la operación es un doble de caminos.
**Especificación**: [terraformación](../../../docs/10-sistemas/mundo/terraformacion/especificacion.md) (estado: aprobado), reglas 11 (encargo del tramo partido) y 12 (absorción); [caminos](../../../docs/10-sistemas/logistica/caminos/especificacion.md) (estado: aprobado), reglas 11 y 12
**Pruebas**: [pruebas.md](../../../docs/10-sistemas/mundo/terraformacion/pruebas.md) (estado: borrador): CA-50d, CA-50g, CA-88a, CA-88b, CA-88c, CA-88d
**Requisitos**: TR-terra-006, TR-terra-008
**ADR**: [ADR-0003](../../../docs/40-decisiones/adr-0003-comandos.md) (estado: aprobado); [ADR-0008](../../../docs/40-decisiones/adr-0008-rejilla-del-terreno.md) (estado: aprobado); [ADR-0016](../../../docs/40-decisiones/adr-0016-geometria-compartida.md) (estado: aprobado), D8
**Resumen del ADR**: cancelar un encargo de camino y crear los que lo sustituyen es una sola operación, atómica con el comando de caminos que la pide.
**Versión del ADR**: la vigente al empezar
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: lo que se añade al encargo entra en el hash; Cerrando siempre termina.
- Prohibido: deshacer lo terminado.
- Límite: proporcional a las celdas de los encargos implicados.

## Criterios de aceptación
- [ ] **CA-88a.** `IRoadWorkOrders` ofrece sustituir un encargo de camino por los de cero o más superficies nuevas, dentro del comando que lo pide. Partido un tramo en obra en dos restos, el encargo viejo se cancela por la regla 12 (empezado: Cerrando) y cada resto tiene un encargo nuevo, en su grupo, para lo que le falta en sus celdas. Lo terminado se queda.
- [ ] **CA-88b, solape.** Ningún encargo nuevo tiene en su huella celdas de la huella del encargo ajeno sin terminar que partió el camino: sus taludes ceden ahí.
- [ ] **CA-88b y CA-50g, absorción.** Un borde vertical del encargo viejo que cubre un encargo nuevo no recibe tramo de cierre ni queda como escalón abierto; un borde que ninguno cubre se cierra como siempre.
- [ ] **CA-50d.** Lo mismo cuando la sustitución viene de editar el tramo (un solo encargo nuevo). Si después se cancela el encargo nuevo, el borde absorbido se cierra con los suyos.
- [ ] **CA-88c.** Con el encargo de la obra nueva de un tramo En reemplazo sin empezar, el viejo pasa a Cancelado sin pasar por Cerrando y sin dejar nada, y cada resto tiene un encargo nuevo sin empezar.
- [ ] **CA-88d (lado de terraformación).** Si el encargo nuevo de un resto no es construible por otra causa (su talud no aterriza), la operación no falla: ese encargo existe en Bloqueado, sin tramos, con su huella, y los de los demás restos se crean igual. Salir de Bloqueado, su marca y su aviso son de la 025 y de avisos.
- [ ] **Determinismo.** La misma sustitución con las superficies en otro orden deja el mismo hash, y los bordes absorbidos pendientes de cerrar entran en el hash.

## Notas de implementación
- La cancelación reutiliza `CancelWorkOrderHandler` como en la 014c; lo nuevo es pasarle qué celdas absorben los encargos nuevos antes de calcular los cierres.
- Para «si después se cancela», el encargo nuevo tiene que recordar las celdas terminadas que hereda: es estado nuevo de `WorkOrders`. La 022 (guardado) tiene que incluirlo.
- `WorkOrders.Create` da hoy por Terminado un encargo sin tramos: el Bloqueado sin tramos necesita su entrada propia.
- `[PREGUNTA: aplicada la recomendada]` Un borde está «cubierto» cuando todas sus celdas sin terminar están en la huella de algún encargo nuevo construible. Si solo lo está en parte, se cierra lo no cubierto. Un encargo nuevo Bloqueado no absorbe nada, porque no hay quien haga ese borde.
- `[PREGUNTA: aplicada la recomendada]` Un encargo viejo ya Bloqueado también se puede sustituir (la 014c rechaza cancelarlo «hasta la 025»): aquí se rechaza la sustitución sin cambiar nada y la 025 lo levanta.

## Fuera de alcance
- Partir el tramo en la red, nodos sueltos y editar (caminos 011 y «obras ajenas sobre caminos»).
- Revalidar y cancelar un Bloqueado (025). Guardado (022).

## Archivos
6 de `src/`, sin margen: un séptimo obliga a parar y consultar.
- src/Simulation/World/Terraforming/RoadWorkOrders.cs
- src/Simulation/World/Terraforming/WorkOrders.cs
- src/Simulation/World/Terraforming/WorkOrders.Roads.cs
- src/Simulation/World/Terraforming/WorkOrderValidation.cs
- src/Simulation/World/Terraforming/CancelWorkOrderHandler.cs
- src/Simulation/World/Terraforming/ClosingBatters.cs
- tests/Simulation.Tests/World/Terraforming/RoadWorkOrdersReplaceTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit con rejilla real y doble de caminos, escrito antes y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: [014b-2](historia-014b-2-obra-ajena-sobre-un-camino.md) (solape con la obra ajena). Implementadas: [014c](historia-014c-cancelar-y-leer-el-encargo-de-un-camino.md) y [016c-2](historia-016c-2-el-cierre-usa-el-vaciado.md). No espera a caminos 011. No va en paralelo con la 014b-3 ni con la 025 (archivos compartidos).
- Desbloquea: [025](historia-025-bloqueado-y-revalidacion.md) y, con ella, [022](historia-022-guardado.md)

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

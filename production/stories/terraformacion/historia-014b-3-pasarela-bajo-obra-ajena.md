# Historia 014b-3: Una obra ajena bajo una pasarela

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Bloqueada (espera a la 014b-2)
> **Capa**: Funcionalidad
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/terraformacion-014b-3-pasarela-bajo-obra-ajena
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-16

## Contexto
Parte de la historia 014b (ver [índice](historia-014b-respetar-caminos-y-borrar-lo-pisado.md)).
**Condición previa**: permisos de la historia 001. No toca `src/Simulation/Roads/`: tablero y pilares llegan por el lector, con un doble.
**Especificación**: [terraformación](../../../docs/10-sistemas/mundo/terraformacion/especificacion.md) (estado: aprobado), regla 11 (bajo una pasarela); [caminos](../../../docs/10-sistemas/logistica/caminos/especificacion.md) (estado: aprobado), reglas 9 y 12
**Pruebas**: [pruebas.md](../../../docs/10-sistemas/mundo/terraformacion/pruebas.md) (estado: borrador): CA-87a, CA-87b
**Requisitos**: TR-terra-006
**ADR**: [ADR-0003](../../../docs/40-decisiones/adr-0003-comandos.md) (estado: aprobado); [ADR-0016](../../../docs/40-decisiones/adr-0016-geometria-compartida.md) (estado: aprobado), D8
**Resumen del ADR**: terraformación lee la pasarela por la vista de solo lectura y avisa por el puerto de lo pisado de que la borra entera.
**Versión del ADR**: la vigente al empezar
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: un sistema no escribe el estado de otro.
- Prohibido: avisar de lo que podría pasar (crecidas, margen del tablero); solo el efecto seguro del plan.
- Límite: proporcional a las celdas de la huella.

## Criterios de aceptación
- [ ] **El lector la describe.** `RoadSegmentFootprint` dice si el tramo es una pasarela y, si lo es, la cota del tablero en cada celda de su franja y sus celdas de pilar, extremos incluidos. Un tramo que no es pasarela no cambia.
- [ ] **CA-87a.** Pasarela construida con el tablero a 105 m y el terreno a 102 m: un relleno bajo ella hasta 104,99 m es construible y la evaluación no lleva aviso de pasarela, con «respetar caminos» y sin ella (su franja no es borde duro mientras no caiga). Al terminar, el puerto no recibe nada.
- [ ] **CA-87b, tablero.** Un relleno que deja el terreno por encima del tablero en un solo punto es construible y la evaluación lleva el aviso de que se pierde esa pasarela, una vez por pasarela.
- [ ] **CA-87b, pilar.** Un corte que rebaja el terreno bajo un pilar (un caso de pilar intermedio y uno de extremo) es construible y lleva el mismo aviso. Un corte bajo el tablero que no toca ningún pilar, no.
- [ ] **Se borra entera, al terminar el tramo.** Al aplicarse el primer tramo que supera el tablero o rebaja un pilar, el puerto recibe esa pasarela entera, identificada por su `SegmentId` del lector; antes no recibe nada.
- [ ] **En obra, igual.** Lo mismo con una pasarela en obra.
- [ ] **Sin empezar no se borra.** Con una pasarela sin empezar no hay aviso de pérdida y el puerto no recibe nada (quién queda Bloqueado es de la 025 y de caminos).

## Notas de implementación
- El aviso es un campo de `WorkOrderEvaluation`, no un motivo de rechazo: no cambia `IsBuildable`.
- La comprobación de tablero y pilares es una función pura sobre alturas objetivo (al evaluar) y alturas tras el tramo (al aplicar); la misma en los dos sitios, sin duplicar. La 025 la reutiliza para CA-65g.
- Rellenar hasta justo la cota del tablero no la borra: la regla 11 dice «por encima».
- `ClosingSurroundings` y los dobles que construyen `RoadSegmentFootprint` siguen compilando: los campos nuevos tienen valor por defecto.

## Fuera de alcance
- La madera que deja la pasarela borrada y el trabajo de desmantelarla (caminos, regla 12, y recursos).
- Bloquear una pasarela sin empezar (025). El texto del aviso (archivos de idioma) y su dibujo (herramienta).

## Archivos
6 de `src/`, sin margen: un séptimo obliga a parar y consultar.
- src/Simulation/World/Terraforming/FootbridgeClearance.cs (nuevo)
- src/Simulation/World/Terraforming/RoadWorkOrders.cs
- src/Simulation/World/Terraforming/RoadConstraints.cs
- src/Simulation/World/Terraforming/WorkOrderValidation.cs
- src/Simulation/World/Terraforming/IRoadOverrunPort.cs
- src/Simulation/World/Terraforming/RoadOverrun.cs
- tests/Simulation.Tests/World/Terraforming/FootbridgeClearanceTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit con rejilla real y dobles del lector y del puerto, escrito antes y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: [014b-2](historia-014b-2-obra-ajena-sobre-un-camino.md) (el puerto de lo pisado). No espera a caminos 018: la geometría llega por el lector. No va en paralelo con la 014b-4 (`RoadWorkOrders.cs`, `WorkOrderValidation.cs`).
- Desbloquea: [025](historia-025-bloqueado-y-revalidacion.md) (CA-65g)

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

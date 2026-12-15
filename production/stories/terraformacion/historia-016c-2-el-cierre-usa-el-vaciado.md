# Historia 016c-2: El cierre que pisa un acopio usa el vaciado

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Lista (tras 016c-1)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: historia/terraformacion-016c-2-el-cierre-usa-el-vaciado
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-15

## Contexto
Parte de la historia 016c (ver [índice](historia-016c-cierre-sobre-un-acopio.md)).
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), reglas 5 y 12
**Pruebas**: `pruebas.md`: CA-94h
**Requisitos**: TR-terra-008, TR-terra-002
**ADR**: ADR-0008 (estado: aprobado); ADR-0006 (estado: aprobado)
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: los cierres que cortan primero, después los que rellenan; el vaciado antes de los tramos que tocan el acopio.
- Prohibido: perder contenido; un cierre que espere tierra.
- Límite: Cerrando siempre termina.

## Criterios de aceptación
- [ ] CA-94h: un cierre que pisaría un acopio con contenido, sin agua, se encarga con su tramo de vaciado antes de los que lo tocan (`CancelWorkOrderHandler` añade el `SegmentTask.Emptying` de la 016c-1); el acopio seco con contenido no cuenta como pisada en `ClosingSurroundings.IsOccupied`.
- [ ] CA-94h (agua): con 70 mm de agua en el acopio el borde queda como escalón abierto por agua (`OpenStepCause.UnderWater`, ya calculado en `ClosingBatters`).
- [ ] Un acopio vacío o un almacenamiento sigue contando como pisada según corresponda; el cierre termina siempre (Cerrando → Cancelado) aunque el vaciado no tenga sitio [PREGUNTA: decidir qué pasa con un vaciado de cierre sin sitio].

## Notas de implementación
- Usa lo de la 016c-1: tramo `Emptying`, `ApplySegmentHandler` con `ClearingOfStores`, `UnderwaterProcess` (un vaciado de cierre bajo agua debe terminar el cierre como un corte de cierre: ver `GoUnderwater`).
- `WorkOrders.AddClosingSegment` solo si hace falta.
- Si pasa de 6 archivos de `src`, partir otra vez.

## Archivos
- src/Simulation/World/Terraforming/CancelWorkOrderHandler.cs
- src/Simulation/World/Terraforming/ClosingSurroundings.cs
- src/Simulation/World/Terraforming/WorkOrders.cs (si hace falta)
- tests/Simulation.Tests/World/Terraforming/ClosingBatterTests.cs
- tests/Simulation.Tests/World/Terraforming/CancelClosingTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 016c-1.
- Desbloquea: 025.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

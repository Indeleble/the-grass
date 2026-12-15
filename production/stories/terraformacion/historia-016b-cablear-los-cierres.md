# Historia 016b: Cablear los cierres en la cancelación y guardar el escalón abierto

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Lista (tras 016a)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: L
> **Rama**: sesion/r183-cierres (cadena 016a, 016b)
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-15

## Contexto
Parte de la historia 016 (ver [índice](historia-016-cierres-y-escalon-abierto.md)).
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), regla 12 y regla 14
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-05d, CA-21c, CA-41b, CA-52, CA-56, CA-75, CA-76a, CA-76b, CA-93e, CA-93i
**Requisitos**: TR-terra-008, TR-terra-002
**ADR**: ADR-0008 (estado: aprobado); ADR-0006 (estado: aprobado)
**Ensamblado**: Simulation
**Reglas del manifiesto (esta capa)**:
- Obligatorio: primero los cierres que cortan, después los que rellenan, por identificador de borde.
- Prohibido: un cierre que espere tierra.
- Límite: Cerrando siempre termina.

## Criterios de aceptación
- [ ] CA-21c, CA-93e: al cancelar un encargo empezado pasa a Cerrando con sus tramos de cierre y solo pasa a Cancelado al terminar el último; sin cierres posibles, pasa directo.
- [ ] CA-75, CA-41b: lo reservado se devuelve antes de calcular los cierres; un cierre que rellena reserva toda su tierra en ese paso.
- [ ] CA-52, CA-05d: durante Cerrando la huella es la de los tramos terminados más la de los cierres; Cerrando siempre termina.
- [ ] CA-56, CA-76a, CA-76b: el escalón abierto es estado de `WorkOrders` (causa y borde), entra en el hash; se consulta con su causa vigente sin cambiar el estado; deja de existir si otra obra quita el desnivel y se parte si cubre solo una parte.
- [ ] CA-93i: con 69 mm se encarga el cierre; con 70 mm queda escalón abierto por agua y el encargo nunca pasa por Bloqueado (`IStockpileWater` de la 017).
- [ ] El hash de la partida cambia (columna nueva en `WorkOrders`): dicho en el informe; la línea base del soak no se renueva (D18).

## Notas de implementación
- Cambia el estado `OpenSteps` de `WorkOrders`; los pasos de cierre usan `AddClosingSegment` (ya existe).
- El vaciado de un acopio pisado por un cierre (CA-94h) es la 016c.

## Fuera de alcance
- Vaciado (016c); absorción de bordes por ediciones de camino (caminos).

## Archivos
- src/Simulation/World/Terraforming/CancelWorkOrderHandler.cs
- src/Simulation/World/Terraforming/WorkOrders.cs
- src/Simulation/World/Terraforming/OpenSteps.cs
- src/Simulation/World/Terraforming/ClosingBatters.cs (si el cableado lo pide)
- tests/Simulation.Tests/World/Terraforming/ClosingBatterTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 016a, 015, 017.
- Desbloquea: 016c, 022, 023, 025.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

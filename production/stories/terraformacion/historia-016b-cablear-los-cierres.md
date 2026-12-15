# Historia 016b: Cablear los cierres en la cancelación y guardar el escalón abierto

> Índice de la partición. Fichas: [016b-1 estado del escalón abierto](historia-016b-1-estado-del-escalon-abierto.md) (Implementada), [016b-2 cablear la cancelación](historia-016b-2-cablear-la-cancelacion.md) (Implementada) y [016b-3 la tierra de los cortes del mismo cierre](historia-016b-3-tierra-de-los-cortes-del-cierre.md) (Lista). Los criterios de abajo se reparten: CA-56, CA-76a, CA-76b y el hash, en la 016b-1; CA-21c, CA-93e, CA-52, CA-05d y CA-93i, en la 016b-2; CA-75 completo y CA-41b con corte (D121), en la 016b-3.

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: **Partida** (2026-12-15) en 016b-1, 016b-2 y 016b-3; esta ficha es el índice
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

## Por qué se para y partición propuesta (2026-12-15)
Con la 016a hecha, el cableado necesita editar a la vez: `CancelWorkOrderHandler` (nuevas dependencias: terreno, sustratos, parámetros, `EarthReservations`, `IStockpileWater`; los tests lo construyen en `CancelWorkOrderTests` y `SurplusDoubles`), `WorkOrders` (estado del escalón, huella durante Cerrando y `AddClosingSegment`), `OpenSteps` (estado y consulta), `ApplySegmentHandler` (hoy solo cierra Started→Finished: falta Cerrando→Cancelado al terminar el último cierre, CA-21c), `SegmentOrder` (cortes de cierre antes que rellenos) y un adaptador nuevo de `IClosingSurroundings` (caminos, huellas ajenas, agua con umbral de la 017, acopios con agua). Son 7 o más.
- **016b-1, estado del escalón abierto** (`WorkOrders.cs`, `OpenSteps.cs` y su consulta): columna en el hash, partir al cubrir una parte, causa vigente, desaparece sin desnivel (CA-56, CA-76a, CA-76b). El hash de la partida cambia aquí.
- **016b-2, cableado de la cancelación** (`CancelWorkOrderHandler.cs`, `ApplySegmentHandler.cs`, `SegmentOrder.cs`, el adaptador de `IClosingSurroundings` y, si hace falta, `WorkOrders.cs` para la huella de Cerrando): CA-21c, CA-41b, CA-52, CA-05d, CA-75, CA-93e, CA-93i.
- Decisión que hace falta: un cierre que rellena con la tierra de un corte del mismo cierre (CA-74) no puede reservarla en el acto, porque `EarthReservations.Reserve` solo ve los cortes terminados. Recomendada: el relleno reserva solo de los acopios y de lo ya comprometido, y si no alcanza queda como escalón abierto por falta de tierra; CA-74 se prueba entonces con la tierra ya en el acopio. Alternativa: dejar que el corte de cierre se termine en el acto de la cancelación (cambia el modelo de trabajo).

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

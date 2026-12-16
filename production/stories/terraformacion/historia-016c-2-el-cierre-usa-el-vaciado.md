# Historia 016c-2: El cierre que pisa un acopio usa el vaciado

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r192-cierre-usa-vaciado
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
- [x] CA-94h: un cierre que pisaría un acopio con contenido, sin agua, se encarga con su tramo de vaciado antes de los que lo tocan (`CancelWorkOrderHandler` añade el `SegmentTask.Emptying` de la 016c-1); el acopio seco con contenido no cuenta como pisada en `ClosingSurroundings.IsOccupied`.
- [x] CA-94h (agua): con 70 mm de agua en el acopio el borde queda como escalón abierto por agua (`OpenStepCause.UnderWater`, ya calculado en `ClosingBatters`).
- [x] Un acopio vacío o un almacenamiento sigue contando como pisada según corresponda; el cierre termina siempre (Cerrando → Cancelado) aunque el vaciado no tenga sitio [PREGUNTA: aplicada la recomendada — si lo que guardan todos los acopios que pisan los taludes no cabe en los demás acopios, el borde queda como escalón abierto con causa `Treads`. La regla 12 dice «un acopio no es causa»: confirmar, o hacer que el vaciado cree un acopio automático].

## Notas de implementación
- Usa lo de la 016c-1: tramo `Emptying`, `ApplySegmentHandler` con `ClearingOfStores`, `UnderwaterProcess` (un vaciado de cierre bajo agua debe terminar el cierre como un corte de cierre: ver `GoUnderwater`).
- `WorkOrders.AddClosingSegment` solo si hace falta.
- Si pasa de 6 archivos de `src`, partir otra vez.
- Un acopio seco ya no contaba como pisada en main (`IStockpileObstacles` no incluye acopios): lo que faltaba era el vaciado. El almacenamiento de logística sigue contando como pisada; el acopio vacío no, su vaciado solo lo retira.
- [PREGUNTA: aplicada la recomendada] si el cierre lleva algún vaciado, sus rellenos no reservan al cancelar: reservan después, con `terraforming.reserve_earth`.
- [PREGUNTA: aplicada la recomendada] lo que el propio encargo tenía comprometido en un acopio que se vacía se libera al cancelar y viaja como tierra libre.
- Si al vaciado de cierre le llega el agua, se abandona y `WorkOrders` abandona con él los taludes que tocan su acopio.

## Archivos
- src/Simulation/World/Terraforming/CancelWorkOrderHandler.cs
- src/Simulation/World/Terraforming/ClosingSurroundings.cs
- src/Simulation/World/Terraforming/WorkOrders.cs
- src/Simulation/World/Terraforming/ClosingBatters.cs
- tests/Simulation.Tests/World/Terraforming/ClosingBatterTests.cs
- tests/Simulation.Tests/World/Terraforming/CancelClosingTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Fallo inicial**: `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~CancelClosingTests"` → 6 fallan, 12 pasan:
- `Cancel_AClosingOverADryStockpile_…` y `Cancel_AClosingOverAnEmptyStockpile_TakesItAway`: `Expected: Emptying, Actual: Cut`
- `Cancel_AClosingWithAnEmptying_…`: `Assert.Contains() Failure` (no hay tramo `Emptying`)
- `Cancel_AClosingOverAStockpileWithNoRoomElsewhere_…` (2 casos): `Assert.DoesNotContain() Failure` (se encarga el talud sobre el acopio)
- `Underwater_AClosingEmptying_…`: `Expected: Cancelled, Actual: Pending`

El caso de 70 mm ya pasaba: el cálculo es de la 016a.
**Verde final**: `5a88cdd1` (historial: `d13244d8` test → `1c2203fd` test → `587a12b1` feat → `460a4e0b` test → `5a88cdd1` fix). Rápidas 1423 + 7992 en verde, lentas de Terraforming 12/12, `dotnet format` limpio, build sin warnings. El hash de la partida no cambia: nada en `src/` ni `tools/` construye todavía el manejador de cancelación con cierres. Sin soak por lo mismo (D18: la línea base no se renueva).

## Dependencias
- Depende de: 016c-1.
- Desbloquea: 025.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (No se ha pasado: ningún camino de `src/` lo activa todavía.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (No cambia lo visible.)
- [x] /revisar-codigo aprobado.

## Revisión de código
Fecha: 2026-12-15 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: CancelWorkOrderHandler.cs, ClosingSurroundings.cs, ClosingBatters.cs, WorkOrders.cs y sus tests
1. El hueco se contaba acopio a acopio: con dos acopios pisados, cada uno contaba el hueco del otro y el cierre no terminaba nunca — Consecuencia: encargo en Cerrando para siempre — Propuesta: arreglado en `5a88cdd1` (test `460a4e0b`).
2. `ClearingOfStores` mueve el contenido y retira el sitio, pero no reescribe las `EarthReservation.Sources` ni los `CommittedOf` de los tramos que lo nombran (de cualquier encargo, también los normales de la 016c-1). Comprobado con un test temporal: un relleno de cierre que reserva antes de aplicarse su vaciado sigue nombrando el sitio retirado — Consecuencia: al devolver o liberar esa tierra se opera sobre un sitio que no existe — Propuesta: deuda (disparador: antes de crear `ClearingOfStores` en la raíz de composición).
3. Los rellenos de un cierre con vaciado reservan después; otro encargo puede llevarse antes la tierra que `ClosingBatters` contó — Consecuencia: relleno de cierre Pendiente sin tierra fuera del modo de validación, contra «un cierre que espere tierra» — Propuesta: deuda (disparador: la historia que cablee quién pide `terraforming.reserve_earth`).
4. El hueco se comprueba al cancelar; si se ocupa antes de aplicarse el vaciado, `NoRoom` lo deja Pendiente — Consecuencia: ese cierre no termina hasta que vuelva a haber hueco — Propuesta: deuda (disparador: historia 025, revalidación).

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)

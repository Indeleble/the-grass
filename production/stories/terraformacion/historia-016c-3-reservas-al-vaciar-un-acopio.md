# Historia 016c-3: Las reservas siguen a lo que sale de un acopio vaciado

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r196-reservas-vaciado
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-16

## Contexto
Defecto de la 026 y la 016c-1, hallado en la revisión de la [016c-2](historia-016c-2-el-cierre-usa-el-vaciado.md) (punto 2): `ClearingOfStores` mueve el contenido y retira el acopio, pero las `EarthReservation.Sources` y los `CommittedOf` de los tramos que lo nombran siguen apuntando al sitio retirado. Afecta a encargos normales y a cierres. Hay que arreglarlo antes de crear `ClearingOfStores` en la raíz de composición.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), reglas 4, 5 («Adónde va lo que guarda»: también lo reservado y lo comprometido, y conserva sus reservas) y 12
**Pruebas**: `pruebas.md`: CA-94d
**Requisitos**: TR-terra-008, TR-terra-002
**ADR**: ADR-0008 (estado: aprobado); ADR-0006 (estado: aprobado)
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: lo reservado y lo comprometido conserva su consumidor y su grupo en el acopio que lo recibe; orden determinista (tramos por identificador, receptores por cercanía).
- Prohibido: perder contenido; dejar una reserva o un compromiso de un tramo vivo nombrando un sitio retirado.
- Límite: si el vaciado no se hace (sin sitio o bajo agua), no se toca nada.

## Criterios de aceptación
- [x] CA-94d (relleno con tierra libre reservada): al aplicarse el vaciado, las `Sources` del relleno nombran el acopio receptor, allí queda reservada la misma cantidad y cancelar su encargo la devuelve libre en el receptor, sin excepción.
- [x] CA-94d (tierra comprometida): el `CommittedOf` de un corte terminado nombra el receptor y allí queda comprometida la misma cantidad para el grupo de su encargo.
- [x] CA-94d (reserva hecha con tierra comprometida): la `Source` conserva su corte y nombra el receptor; cancelar el relleno la devuelve a la tierra comprometida del grupo en el receptor y al registro de su corte.
- [x] Si lo reservado no cabe entero en el primer receptor, se parte entre receptores por cercanía y la suma no cambia.
- [x] Si el corte ya tenía tierra comprometida de la misma variante en el receptor, queda un solo registro con la suma.
- [x] Sin sitio en los demás acopios, o con agua en el pisado, reservas, compromisos y registros quedan como estaban.
- [x] [PREGUNTA: aplicada la recomendada — la reserva o el compromiso de un tramo se reasigna al acopio que recibe lo vaciado, partido entre varios si hace falta. Como el vaciado es todo o nada (si no cabe, `NoRoom` y, en un cierre, D124), al retirarse un acopio siempre cabe y no queda caso de liberarla; la única liberación sigue siendo la de la 016c-2, la tierra comprometida del propio encargo al cancelarlo.]

## Notas de implementación
- Lo que no es de ningún tramo de terraformación sigue viajando por `IReservationCarrier`.
- Un relleno terminado (su tierra ya está puesta) y un tramo cancelado no se reescriben; un muro terminado sí, porque demolerlo devuelve su reserva.
- Fuera de alcance: los almacenamientos de logística, que vacía su dueño por `IStoragePort` sin decir adónde va cada cosa.

## Archivos
- src/Simulation/World/Terraforming/SetAsideRelocation.cs (nuevo)
- src/Simulation/World/Terraforming/ClearingOfStores.cs
- src/Simulation/World/Terraforming/ApplySegmentHandler.cs
- src/Simulation/World/Terraforming/Segments.cs
- src/Simulation/World/Terraforming/WorkOrders.cs (de la revisión)
- tests/Simulation.Tests/World/Terraforming/SetAsideRelocationTests.cs (nuevo)
- tests/Simulation.Tests/World/Terraforming/ClearingOfStoresTests.cs (solo la firma)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Fallo inicial** (`5d054875`): 6 fallan, 2 pasan (los dos de «no se toca nada»):
- `Cancel_AfterTheEmptying_GivesTheReservationBackFreeAtTheReceiver`: `KeyNotFoundException: There is no site 1.`
- `Apply_TheEmptying_SplitsAReservation…`: `Collections differ` (la `Source` sigue en el sitio 1)
- `Apply_TheEmptying_JoinsWhatTheCutAlreadyKept…`: `Site 1 has not that much reserved.` (lo comprometido iba por `Follow`, sin grupo)
**Verde final**: 418935fc (historial: 5d054875 test, 63e9af8c feat, 43209bfb test, 418935fc fix). Rápidas 1434 + 8068 en verde, lentas de Terraforming 12/12, dotnet format limpio, build sin warnings. El hash de la partida no cambia: nada en src/Simulation/Session, src/Game ni tools/ crea encargos. Línea base del soak sin tocar (D18).

## Dependencias
- Depende de: 026, 016c-1, 016c-2.
- Desbloquea: crear `ClearingOfStores` en la raíz de composición.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (No se ha pasado: ni la partida ni SimCli crean encargos todavía.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (No cambia lo visible.)
- [x] /revisar-codigo aprobado.

## Revisión de código
Fecha: 2026-12-16 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: SetAsideRelocation.cs, ClearingOfStores.cs, ApplySegmentHandler.cs, Segments.cs, WorkOrders.cs y sus tests
1. El lote se olvidaba con un muro terminado que aún guardaba material reservado de un corte: el vaciado lanzaba "Site 1 has not that much reserved" — Consecuencia: excepción en mitad de un tramo — Propuesta: arreglado en 418935fc (test 43209bfb). Por el código, demoler ese muro pasaba por el mismo grupo; la demolición no tiene test propio de este caso.
2. WorkOrders.GiveUpBattersOver cancela taludes sin devolver lo que tuvieran reservado — Consecuencia: tierra reservada para siempre por un tramo cancelado, si el relleno reservó antes de abandonarse su vaciado (por lectura, sin test) — Propuesta: deuda (disparador: la historia que cablee quién pide terraforming.reserve_earth).
3. IStoragePort.Empty no dice adónde va cada cosa, y ReserveWall puede reservar en almacenamientos de logística — Consecuencia: el mismo defecto de esta historia con un almacenamiento que se vacía entero — Propuesta: deuda (disparador: implementar IStoragePort en logística).
4. IReservationCarrier.Follow no lleva grupo — Consecuencia: lo comprometido por alguien que no sea un tramo no se podría acarrear — Propuesta: deuda (disparador: el primer sistema fuera de terraformación que comprometa material en un acopio).

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)

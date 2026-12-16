# Historia 016c-3: Las reservas siguen a lo que sale de un acopio vaciado

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Lista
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
- [ ] CA-94d (relleno con tierra libre reservada): al aplicarse el vaciado, las `Sources` del relleno nombran el acopio receptor, allí queda reservada la misma cantidad y cancelar su encargo la devuelve libre en el receptor, sin excepción.
- [ ] CA-94d (tierra comprometida): el `CommittedOf` de un corte terminado nombra el receptor y allí queda comprometida la misma cantidad para el grupo de su encargo.
- [ ] CA-94d (reserva hecha con tierra comprometida): la `Source` conserva su corte y nombra el receptor; cancelar el relleno la devuelve a la tierra comprometida del grupo en el receptor y al registro de su corte.
- [ ] Si lo reservado no cabe entero en el primer receptor, se parte entre receptores por cercanía y la suma no cambia.
- [ ] Si el corte ya tenía tierra comprometida de la misma variante en el receptor, queda un solo registro con la suma.
- [ ] Sin sitio en los demás acopios, o con agua en el pisado, reservas, compromisos y registros quedan como estaban.
- [ ] [PREGUNTA: aplicada la recomendada — la reserva o el compromiso de un tramo se reasigna al acopio que recibe lo vaciado, partido entre varios si hace falta. Como el vaciado es todo o nada (si no cabe, `NoRoom` y, en un cierre, D124), al retirarse un acopio siempre cabe y no queda caso de liberarla; la única liberación sigue siendo la de la 016c-2, la tierra comprometida del propio encargo al cancelarlo.]

## Notas de implementación
- Lo que no es de ningún tramo de terraformación sigue viajando por `IReservationCarrier`.
- Un relleno terminado (su tierra ya está puesta) y un tramo cancelado no se reescriben; un muro terminado sí, porque demolerlo devuelve su reserva.
- Fuera de alcance: los almacenamientos de logística, que vacía su dueño por `IStoragePort` sin decir adónde va cada cosa.

## Archivos
- src/Simulation/World/Terraforming/SetAsideRelocation.cs (nuevo)
- src/Simulation/World/Terraforming/ClearingOfStores.cs
- src/Simulation/World/Terraforming/ApplySegmentHandler.cs
- src/Simulation/World/Terraforming/Segments.cs
- tests/Simulation.Tests/World/Terraforming/SetAsideRelocationTests.cs (nuevo)
- tests/Simulation.Tests/World/Terraforming/ClearingOfStoresTests.cs (solo la firma)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Fallo inicial**: pendiente.
**Verde final**: pendiente.

## Dependencias
- Depende de: 026, 016c-1, 016c-2.
- Desbloquea: crear `ClearingOfStores` en la raíz de composición.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

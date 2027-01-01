# Revisión previa de `sesion/r896-137` (herramientas 137)

Fecha: 2026-12-27 · Sesión: r898-previa-r896 · Alcance: `git diff main...sesion/r896-137` (`fac2001f`..`aa330c95`, 7 commits)
Repaso: 2026-12-27 · Sesión: r901-repaso-r896 · `ea7e43c0`..`e8c38d64` (3 commits)

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

m1 y m2 quedan cerrados. El repaso no encuentra hallazgos nuevos.

## Filtro sin modelo
- Primera pasada: `comprobar-premisas.ps1` (Roads y Session) y `comprobar-historia.ps1 -Rama` sin hallazgos; `git merge-tree` con `main`, sin conflictos. `comprobar-deuda.ps1 -Rama`: una EXACTA, TD-465, con destino: caminos 035.
- Repaso: `comprobar-deuda.ps1 -Archivos` sobre `CancelRoadHandler.cs`: solo CARPETA.
- No he compilado ni pasado tests (lo pide el encargo). El verde es el que anota la ficha sobre `970d586a` (`Roads`: 1.317 rápidas y 29 lentas); `e8c38d64` solo toca la ficha.

## Hallazgos

### m1 · menor · `CancelRoadHandler` repetía el cuerpo de `RoadEliminations.EndAll` · CERRADO (`970d586a`)
- `Apply` llama ahora a `EndAll` con `Cancellable(command.Road)`.
- Mismo resultado, leído en el código: los tres estados cancelables van por la rama `default` de `End`, que es el `Cancel` de antes; ninguno tiene reemplazo propio, así que `Leaving` recibe los mismos tramos; y cancelar uno no termina otro de la lista.
- El commit `refactor` va aparte. Es el sexto archivo de producción, anotado en la ficha.

### m2 · menor · faltaba un test con dos vecinos que rehacer a la vez · CERRADO (`ea7e43c0`)
- `DeleteSegments_TwoOfAJunction_EachOfTheTwoThatStayAsksAgainOnce` borra dos tramos de `Junction()`. Comprueba que las órdenes anteriores de los cuatro quedan canceladas, que se crean exactamente dos y que cada tramo que queda tiene una sin empezar.
- Rehacerlos juntos y luego uno a uno crearía órdenes de más y el test fallaría.
- El ayudante pasa a `AssertAskAgainOnce` con varios que quedan; para los dos tests que ya lo usaban comprueba lo mismo que antes.
- Sin fallo inicial porque cubre un comportamiento que ya existía; la ficha lo dice.

## Comprobado y correcto (primera pasada)
- **Todos o ninguno.** `Validate` recorre la lista entera antes de que `Apply` toque nada. Mira primero si todos existen y después si todos pueden terminar, así que `no_such_target` gana esté donde esté. Terminar un tramo no invalida a otro de la lista: `CanCancel` depende solo del estado de la propia orden, y cancelar una no mueve las demás.
- **En reemplazo.** {viejo} y {viejo, obra} cancelan la obra una sola vez, por `HasLiveSection`. Con la obra primero (id menor que las partes), cancelarla devuelve las partes a `Built` o `Cut` y después se desmantelan: transición válida. Con una sola parte en la lista, la otra vuelve. Si la obra tiene la orden bloqueada, se rechaza todo.
- **Vecinos una sola vez.** `Leaving` se lee antes de cambiar la red y `LayNeighbours` se llama una vez, con todos ya terminados. Los vecinos van sin repetir, y el intento uno a uno solo ocurre si el conjunto falla antes de cambiar nada (`TryLay`). Los tramos de la lista ya no están vivos y no piden orden.
- **Refactor de `DeleteSegment` y `Dismantle`.** El primero queda igual. El segundo añade a `Leaving` las obras de reemplazo, que ya entraban porque heredan el camino del viejo (`MoveNodeHandler.Apply`). Cambia el orden de `GivenUp`, pero solo se consulta como conjunto (`WasChangedByOneGivenUp`, `TakesBackBanks`).
- **Determinismo.** `CheckShape` obliga a ids ascendentes sin repetir, se termina en ese orden y los vecinos van por id. Sin azar, reloj ni recorridos de conjuntos sin ordenar.
- **Códec.** Cuenta y luego ids; sin reservar memoria por la cuenta, y con `InvalidDataException` si el id no es positivo. Mismo patrón que `roads.build`. Al leer no se comprueba el orden ni que haya elementos, como en los demás comandos: con una lista repetida o vacía de un guardado corrupto, `EndAll` no lanza excepción.
- **Registro.** Tipo, códec y manejador montados en `SessionRoads`; las tres listas de tests, ampliadas. El identificador ya está en el glosario.
- **TDD.** Test (`4344cfab`) antes que implementación (`71d9d895`), con fallos por aserción; los refactors, en commits aparte.

## Lo que queda apuntado
- TD-465: el comando deja las mismas filas muertas que los borrados de hoy. No se paga aquí porque quitar filas cambia el hash y el guardado; la recoge caminos 035.

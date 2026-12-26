# Revisión previa de `sesion/r896-137` (herramientas 137)

Fecha: 2026-12-27 · Sesión: r898-previa-r896 · Alcance: `git diff main...sesion/r896-137` (`fac2001f`..`aa330c95`, 7 commits)

Veredicto: CON DEFECTOS
Hallazgos abiertos: 2 (0 serios, 0 medios, 2 menores)
Deuda solucionable pendiente: 1 (m1)

No he encontrado ningún fallo de comportamiento. Quedan una duplicación que la rama ya casi resuelve y un caso de CA-H137-1 sin test.

## Filtro sin modelo
- `comprobar-premisas.ps1` (Roads y Session del worktree r896-137) y `comprobar-historia.ps1 -Rama`: sin hallazgos. Árbol de r896-137 limpio; `git merge-tree` con `main`, sin conflictos.
- `comprobar-deuda.ps1 -Rama`: una EXACTA, TD-465 (filas muertas), con destino: caminos 035. El resto, CARPETA.
- No he compilado ni pasado tests (lo pide el encargo). Fallo inicial, verde y hash son los de la ficha; lo que sigue sale de leer el código.

## Hallazgos

### m1 · menor · `CancelRoadHandler` sigue repitiendo el cuerpo que la rama acaba de extraer · ABIERTO (deuda solucionable)
- `CancelRoadHandler.cs:27-46` hace lo mismo que `RoadEliminations.EndAll` (`EditRoadHandlers.cs`): `Leaving`, terminar cada tramo y `LayNeighbours`. Su bucle es además una copia de `RoadEliminations.Cancel`.
- Consecuencia: un cambio en cómo se rehacen los vecinos hay que hacerlo en dos sitios, y cancelar un camino puede acabar distinto de borrarlo.
- Arreglo: que `Apply` llame a `EndAll` con `Cancellable(command.Road)`. No cambia el resultado: esos tramos solo están `ConfirmedNotStarted`, `UnderConstruction` o `Blocked`, no tienen reemplazo propio y `End` los lleva a `Cancel`. La duplicación es anterior a la rama, pero el método común nace aquí. Commit `refactor` aparte; sería el sexto archivo de producción.

### m2 · menor · ningún test del comando nuevo deja dos vecinos que rehacer a la vez · ABIERTO
- CA-H137-1 dice «cada vecino […] cancela como mucho una orden y pide como mucho una». En `DeleteSegmentsNeighboursTests.cs:41` y `:54` solo queda un tramo, así que `changed` tiene siempre un elemento.
- Sin cubrir: rehacer varios juntos en `RoadSectionsAgain.LayNeighbours`. Escenario: si un cambio futuro rehiciera el grupo y luego otra vez uno a uno, cada vecino pediría dos órdenes y estos tests seguirían verdes.
- Arreglo: borrar dos de los cuatro tramos de `Junction()` y comprobar que se crea como mucho una orden por cada uno de los dos que quedan, y que se cancela como mucho la que tenía. Si con ese montaje no cambian los dos, usar otro en el que sí.

## Comprobado y correcto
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
- El verde de la ficha es de `1fd3e9d3`; después solo se quitan dos `using` en tests (`c6c0c757`). Lo cubre la batería tras los arreglos.

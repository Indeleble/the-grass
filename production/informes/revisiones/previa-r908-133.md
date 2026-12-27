# Revisión previa de `sesion/r908-133` (herramientas 133)

Fecha: 2026-12-27 · Sesión: r910-previa-r908 · Alcance: `git diff main...sesion/r908-133` (`6f4c1ebb9`..`1170449ca`, 7 commits)

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

Primera pasada: un medio y dos menores. Los tres quedan cerrados en el repaso (abajo).

## Repaso (2026-12-27, r912-repaso-r908): `47a5b9cfc` y `f3671e773`
Solo lectura del diff y de los dos archivos de producción; sin compilar ni pasar tests. El test va antes que el arreglo; los fallos y el verde son los que anota la ficha.
- **M1, cerrado.** `Take`, los pasos de deshacer y rehacer y `Return` filtran con `IsStillErasable` (vivo y `CanEnd`). Lo que pierde la marca así se cuenta en `LostMarks`. Con test: marcada, paso deshecho y orden rechazada. CA-9 y CA-11 precisados en la ficha.
- **m1, cerrado.** `Take` y `Return` reciben `Queued` y no añaden obras en cola. `Settle` saca antes la orden que vuelve, así que solo se excluyen las demás. Con los dos tests.
- **m2, cerrado.** No se cuentan las obras de un tramo que estaba marcado, tomadas de la red anterior. Con test: mueren los dos (1), solo la obra (0) y W pasa a W' (0). `_live[id]` existe para todo lo marcado, porque `Mark`, `Return` y `Take` solo guardan lo vivo.
- Sin hallazgos nuevos.

## Filtro sin modelo
- `comprobar-premisas.ps1` y `comprobar-historia.ps1 -Rama`: sin hallazgos. `comprobar-deuda.ps1 -Rama`: solo TD-479, de CARPETA (la historia no toca `ReadOnlyReadersTests.cs`). `git merge-tree` con `main`: sin conflictos. Árbol de la rama limpio.
- No he compilado, pasado tests ni abierto el juego (lo pide el encargo). El verde es el que anota la ficha; los escenarios salen de leer el código.

## Hallazgos de la primera pasada (cerrados)

### M1 · medio · una pasarela marcada que se termina bloquea el borrado entero
- `RoadEditMarks.Take` (línea 93) y `StillLive` (184) solo miran si el tramo sigue vivo (`_live`). `CanEnd` (146) solo se consulta al marcar (66). Un tramo marcado que deja de poder borrarse conserva su marca, sin aviso.
- Escenario: una pasarela sin terminar se puede marcar (CA-H133-6). El jugador la marca junto con otros tres tramos y deja correr el juego; la obra acaba (`RoadWorkProgress.LaySurface` la pasa a `Built`). Al confirmar, `DeleteSegmentsHandler.Validate` rechaza la orden entera con `not_editable`. `Return` devuelve los cuatro como **un solo paso**, con la pasarela dentro: confirmar otra vez da lo mismo, y deshacer quita los cuatro. El motivo no dice cuál estorba, y el jugador tiene que volver a marcar los otros tres.
- Pasa igual si la pasarela se termina con la orden ya en cola.
- Arreglo: que `Take` y `Return` conserven solo lo vivo que además cumple `CanEnd`, y que lo que pierde la marca así cuente en `LostMarks` como lo que muere (CA-H133-11). Lo que depende de la orden de obra sigue decidiéndolo la simulación (CA-6).
- Tests: pasarela marcada que pasa a `Built` (pierde la marca, se cuenta, los demás siguen); lo mismo en un paso deshecho; orden rechazada con la pasarela ya terminada (vuelven los otros). Conviene precisar CA-9 y CA-11 en la ficha: «vivas y que aún se pueden borrar».

### m1 · menor · `StillLive` vuelve a marcar una obra que ya está en cola
- `Mark` quita lo que está en cola (línea 70), pero `StillLive` añade las obras de reemplazo (187) sin mirar la cola. Incumple CA-H133-10.
- Escenario, con la obra W que reemplaza a P-N y N-Q (la cuarta decisión de la ficha): se marca P-N y se confirma (en cola P-N y W). Se marca N-Q: entra solo N-Q. Llega otra publicación con la red cambiada antes de que la orden se aplique: W queda marcada y en cola a la vez. Si se confirma entonces, la segunda orden lleva W, que la primera ya ha cancelado, y se rechaza entera con `no_such_target`; si no se confirma, sale un aviso de marca perdida que el jugador no ha causado.
- Hoy no se llega jugando: una obra que reemplaza a varios la trae la 138 (aplazada). Es menor por eso, pero la rama ya declara y aplica esa regla, y el arreglo es pequeño.
- Arreglo: pasar `Queued` a `Take`, como a `Mark`, y no añadir obras que estén en la cola. En `Return` no hace falta excluir la orden que vuelve (`Settle` ya la ha sacado), pero sí las demás. Con test.

### m2 · menor · `LostMarks` cuenta un reemplazo como dos marcas
- `Take` cuenta ids muertos (línea 103). Un tramo en reemplazo y su obra son una sola cosa para el jugador (CA-H133-5, y así los cuenta CA-H145-2 en el resumen).
- Escenarios: se marca un tramo en reemplazo (el resumen dirá «1 tramo») y otra orden elimina los dos: el aviso dice 2. Si se mueve otra vez el nodo, W pasa a W' y W' se marca sola (`HandOverReplacements`): el jugador no pierde nada y el aviso dice 1.
- La 145 no puede corregirlo desde fuera: solo recibe el número.
- Arreglo: no contar una obra perdida que estaba marcada junto con su tramo viejo. Basta con contar, con la red anterior, solo los perdidos que no reemplazaban a otro marcado. Tests: mueren los dos (1); se cancela solo la obra (0, el viejo sigue marcado); W pasa a W' (0).

## Lo que he mirado y está bien
- **Uniones de la 143.** Los dos tramos viejos pasan a `Replaced` y nace un id nuevo. Una marca sobre uno de ellos se pierde y se cuenta; el unido no se marca solo (CA-H133-11). `Built` y `Replaced` llegan en el mismo paso, así que la vista no ve el estado intermedio.
- **Dos órdenes seguidas sobre la misma T**, con la 143: si la primera borra el ramal y une los otros dos, la segunda, que borraba uno de ellos, se rechaza con `no_such_target`. Vuelve lo que siga vivo y se da el motivo, también si no queda nada: es lo que pide CA-H133-9.
- **Obras y reemplazos.** Marcar el viejo o su obra da el mismo conjunto. `EndAll` acepta los dos ids en el comando: salta el que ya ha terminado al eliminar el otro.
- **Tramo partido** por otro camino: `Split` es final, la marca se pierde con aviso y las partes no se marcan. Un camino nuevo no puede cortar uno en reemplazo (`road_being_replaced`).
- **Deshacer y rehacer.** Los pasos vacíos o repetidos tras un cambio de red se quitan de las dos pilas y en el orden correcto (la de rehacer, desde el final). Marcar algo nuevo o recibir un rechazo borra lo que se podía rehacer, como dice la regla 6.
- **Rechazo.** La red se lee antes que los resultados, así que `Return` filtra con lo que queda después. Varias órdenes del mismo paso vuelven en orden de aplicación, cada una en su paso (regla 8). `_sent` y el `OrderTracker` propio no se desajustan: todo entra por `Confirm`.
- **Marcas que vuelven con trazos ya empezados.** Quedan los dos a la vez; CA-H145-1 ya lo recoge.
- **Arquitectura.** Sin Godot, sin valores de balance, y `DeleteSegmentsCommand` añadido solo a la lista de lo que la vista puede nombrar para confirmar. Parámetro opcional en `RoadToolFeed`: `ValleyView` no cambia. `Take` sale enseguida si la red es la misma instancia.
- **TDD.** El test va antes (`6f4c1ebb9`), con fallos por aserción anotados. El refactor va aparte.

## Las cuatro decisiones `[PREGUNTA]` aplicadas
1. **La obra que aparece después se marca con su tramo:** correcta. Eliminar el viejo cancela su obra (`RoadEliminations.End`); si no se rayara, se borraría algo no señalado. Falta la excepción de la cola (m1).
2. **Obra que reemplaza a varios:** correcta. Coincide con CA-H138b-5 y con la simulación, que devuelve a `Built` los no borrados al cancelar la obra.
3. **Un camino cerrado cuenta como dos ramas en su nodo:** correcta. Con un ramal más suma tres y es una unión; la 143 tampoco une ese caso (CA-H143-3).
4. **Motivo y marcas perdidas hasta la siguiente acción sobre las marcas:** correcta. Un «Supr» rechazado no los quita, y el diálogo de la 145 (CA-4) cubre la marca que se pierde justo antes de confirmar.

Ninguna contradice la especificación aprobada. Quedan para el visto bueno del usuario al cerrar.

## Deuda
Nada queda apuntado como deuda: los tres hallazgos se han arreglado en la rama. La copia parcial de `CanEnd` en la vista está justificada, porque las órdenes de obra no se publican y la simulación vuelve a validar.

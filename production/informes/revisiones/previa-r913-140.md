# Revisión previa de `sesion/r913-140` (herramientas 140)

Fecha: 2026-12-27 · Sesión: r914-previa-r913 · Alcance: `git diff main...sesion/r913-140` (`4d800967c`..`0bc59647f`, 4 commits)

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

Repaso corto de la principal (vía corta, 2026-12-27): `e49f870ac` cierra m4 (un comentario y la ficha). Aprobada.

Primera revisión: un medio, que era de fichas y no de código (M1), y tres menores. Los ocho criterios están implementados y con test; ningún hallazgo serio. Los cuatro están cerrados; el repaso deja uno menor nuevo (m4, un comentario).

## Repaso de los arreglos
Fecha: 2026-12-27 · Sesión: r919-repaso · Commits: `5dbdeec48` (tests), `bdfa77212` (arreglo), `b7bba70f4` (ficha). Leído el código, sin compilar ni pasar tests; el verde (`Tools` 865/865) es el que anota la ficha. Premisas, ficha y deuda, sin avisos; sin conflictos con `main`.
- **M1, cerrado.** La 141 tiene el criterio (CA-H141-7), `RoadToolNode.cs` y `MetresPerPixelAt` compartido, y queda en 4 archivos; los textos son de la 148.
- **m1, cerrado.** Cada lista se conserva por separado: `Highlight` y `Select` solo sueltan la suya, y `Marked` y `Queued` se rehacen si el controlador da otra lista. Una red nueva las rehace todas, como debe. Dos tests comprueban que las otras tres son la misma instancia.
- **m2, cerrado.** `Place` pide confirmar en el último punto antes de mirar las marcas; después, las marcas frenan reabrir un trazo y poner un punto, con imán y sin él. Tests de los dos casos.
- **m3, cerrado.** El comentario ya dice lo que hace la escena.

### m4 · menor · abierto · se sigue diciendo que los textos los pone la 141
- `RoadEditInput.cs:21`, resumen de `RoadEditReasons`: «which story 141 adds to the languages». Desde el arreglo de M1 los añade la 148.
- En la ficha de la 140, lo mismo en CA-H140-3, «Fuera de alcance» y la primera decisión propia; y «Para la 141» aún dice que `RoadToolNode` no está en los archivos de la 141.
- Arreglo: quitar la historia del comentario («the ids of the texts») y corregir esas líneas de la ficha. Cabe en la vía corta; no necesita test.

## Filtro sin modelo
- `comprobar-premisas.ps1` (en el worktree de la rama), `comprobar-historia.ps1 -Rama` y `comprobar-deuda.ps1 -Rama`: sin hallazgos. `git merge-tree` con `main`: sin conflictos. Árbol de la rama limpio.
- No he compilado, pasado tests ni abierto el juego (lo pide el encargo). El verde es el que anota la ficha; los escenarios salen de leer el código.

## Hallazgos de la primera revisión

### M1 · medio · el freno de Trazar con marcas pendientes no lo cablea ninguna historia
- `RoadToolInput.ErasuresPending` (línea 37) vale `false` por defecto y es `init`: solo se puede dar donde se construye, en `src/Game/Tools/RoadToolNode.cs:111`. Lo mismo su evento `Refused`: `_input` es privado del nodo.
- La ficha de la 140 lo avisa, pero la 141 no lo recoge ni en sus criterios ni en sus archivos. Si se hace tal como está escrita, en el juego se ponen puntos con marcas pendientes (CA-H140-6 sin efecto) y ningún test lo ve.
- Con `RoadToolNode.cs`, la 141 pasa de 5 a 6 archivos, y el tope para `Lista` es 5.
- Arreglo (la principal, en la ficha de la 141; no toca código):
  1. criterio nuevo: en Trazar con marcas pendientes el clic no pone puntos y el motivo sale junto al cursor, en los dos idiomas;
  2. `RoadToolNode.cs` en «Archivos». De ahí sale también `MetresPerPixelAt`, hoy en una clase privada (línea 293), que `RoadEditPicking` necesita: se comparte, no se copia;
  3. sacar los dos `.po` y el test de claves a una historia pequeña de textos, como la 147. La 141 queda en 4 archivos. Esa historia lleva las seis claves de `RoadEditReasons` y puede ir ya.

### m1 · menor · mover el cursor rehace también lo marcado y lo que está en cola
- `RoadEditSight.Highlight` (línea 83) y `Select` (74) ponen `_drawing = null`, y `Drawing` (42) crea de nuevo las cuatro listas aunque solo cambie una.
- Escenario: 40 tramos marcados y el cursor pasa por encima de varios caminos. Cada cambio de resaltado da una lista `Marked` nueva con lo mismo dentro. El dibujo se compara por referencia (lo dice su propio test), así que la 141 volvería a hacer todas las mallas rayadas, contra su «Rendimiento». `RoadEditSight.cs` no está en sus archivos.
- Arreglo: conservar cada lista mientras no cambie lo suyo (red, resaltado, selección, `Marked` o `Queued`).
- Test: con un tramo marcado, cambiar el resaltado deja la misma instancia de `Drawing.Marked`, `Selected` y `Queued`.

### m2 · menor · con marcas que vuelven, el clic en el último punto deja de confirmar
- `RoadToolInput.Click` (54) mira `ErasuresPending` antes de resolver el punto, así que tapa también `OnLastPoint` en `Place`, que pide confirmar y no pone ningún punto (081a).
- Escenario: se confirma un borrado, se pasa a Trazar y se empieza un trazo antes de que la orden se aplique. La orden se rechaza y sus marcas vuelven. El clic en el último punto dice «marcas pendientes», mientras que Intro y el doble clic siguen funcionando. CA-H140-6 solo frena poner puntos.
- Arreglo: comprobar las marcas después de `OnLastPoint`, antes de reabrir un trazo o poner un punto. Test: con marcas y `OnLastPoint`, sale `ConfirmRequested` y no `Refused`.

### m3 · menor · comentario falso en el test
- `RoadEditInputTests.cs`, resumen de la clase: «A pixel of the screen is a metre». La escena usa 0,5 m por píxel, y el primer test lo contradice. Lo correcto es lo que dice `RoadEditScene`: un punto de la pantalla es ese metro del suelo; la escala va aparte.

## Las decisiones que aplicó
1. **Motivos como ids de texto:** correcta. `Ca23` rechaza un `TextKey` cuya clave no esté en inglés, y los textos no son de esta historia; `ToolPlan.PlacePoint` ya devuelve así sus motivos. Contrapartida: hasta que haya textos, nada comprueba que las seis claves existan (lo cubre el punto 3 de M1).
2. **La selección se conserva tras Supr:** correcta. La especificación no pide soltarla. Otro Supr no hace nada, Esc la suelta primero sin tocar las marcas, y al aplicarse el borrado se suelta sola (CA-7).
3. **Clic sin suelo:** correcta. «Clic en vacío suelta» (regla 15, caso 5) habla del suelo sin nada; fuera del mapa o en el cielo no hay punto resuelto, y las reglas 2c y 11 tampoco actúan ahí.
4. **Nodo como eje de un punto, con el ancho mayor:** correcta; la 141 debe dibujar un eje de un solo punto como disco.
5. **El doble clic termina el trazo con marcas:** correcta; refuerza m2.

Las 2 y 3 se notan al jugar: quedan para el visto bueno del usuario al cerrar.

## Lo que he mirado y está bien
- **Resaltado sin reservas.** La consulta se repite solo si cambian la red (por referencia), el punto, el radio o la selección, y también si la vista soltó el resaltado. La red publicada no vuelve a un almacén común: guardarla es seguro.
- **Vida de la selección.** `Take` usa el índice de tramos vivos, el mismo criterio que `RoadEditMarks`. Con una unión de la 143, el tramo y el nodo desaparecidos se sueltan y el camino vivo se conserva. `RoadEditSelection.Click` no recibe una selección muerta.
- **Orden de lectura.** Si `Take` y `PublicationApplied` se llaman al revés, el dibujo se corrige solo: compara las listas y descarta los ids que no están vivos.
- **Volver y cambiar de herramienta.** Selección, punto del trazo y salir, en el orden de la regla 2b; el clic derecho no sale. El resaltado solo no gasta un Esc.
- **Terreno.** Usa el mismo `RoadToolInput`; con el valor por defecto no cambia nada.
- **Arquitectura y TDD.** Sin Godot, sin valores de diseño (el radio llega de `data/` por parámetro), test antes que la implementación y refactor aparte.

## Para la 141, además de M1
- Llamar a `Take` y `Hover` cada fotograma, también fuera de Editar, para que `Hover` apague el resaltado; con el cursor sobre la interfaz, `null`.
- Intro y Supr pasan por `DialogInputGuard` y por «hay un campo de texto con el teclado», como en `RoadToolNode`.

## Deuda
Ninguna. El destino de lo que la 140 deja a la 141 (M1) ya está en las fichas 141 y 148.

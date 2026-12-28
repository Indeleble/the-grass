# Revisión previa: `sesion/r1095-campo-excavado` (suavizado 003 y 004)

Revisión independiente (`r1096-revision-campo`), 2026-12-28, sobre `main...aac4a785b`. Leído todo el código y los tests nuevos. S1, M1, M2 y m1 están comprobados con sondas desechables sobre una copia temporal de la rama, en Release. No he repetido la batería.

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

Repaso de los arreglos (`aac4a785b..75231cf7a`, 2026-12-28): S1, M1, M2, m1 y m2 están cerrados. El arreglo de M2 trajo un defecto nuevo, M3.

Segundo repaso (`75231cf7a..bc75e238a`, 2026-12-28), solo M3 y solo leyendo, sin ejecutar pruebas ni sondas: M3 está cerrado.
- **Arreglo correcto:** `Enqueue` solo admite trozos con casillas excavadas o con valores que borrar. La lista de casillas se renueva antes de encolar, así que una zanja recién publicada no se descarta. Si el relieve llega antes que el encargo, el trozo entra después por `DugField.Update`, cuyo alcance cubre todo lo que `Covers` puede aceptar.
- **Test correcto:** cambia todo el mapa con tope 1 y exige `[12]` y `[13]` en las dos primeras llamadas. Va en un commit anterior al arreglo y falla con una aserción (`[]`), según la ficha y como corresponde al código anterior.
- **Límite que queda, asumible:** los trozos ya excavados siguen compartiendo la cola por orden de llegada; la espera depende de lo excavado, no del tamaño del mapa.
- **Apuntado, para la principal:** la ficha dice que en la primera pasada de `Presentation.Tests` falló 1 test sin identificar, y que la segunda dio 3609 de 3609. No sé cuál fue ni si tiene que ver con la rama, y sin su nombre no se puede arreglar. Destino: la batería completa al integrar; si vuelve a fallar, anotar el nombre y tratarlo como hallazgo.
- La ficha no dice que se haya pasado `comprobar-antes-de-revisar` tras los arreglos.

## Repaso de los arreglos
**M3 (medio, cerrado en `c4d173424`). Los trozos sin nada excavado gastan el tope y retrasan los que sí lo tienen** (`UndugGround.cs`, `Enqueue`, `RefillPending`, `StaleChunks`).
- **Causa:** se encola todo trozo cuyo relieve, sustrato o hierba ha cambiado, y sus vecinos, tenga o no casillas excavadas. Cada uno cuenta para el tope aunque `Refill` no haga nada, y la cola va por orden de llegada.
- **Comprobado con una sonda:** mapa de 16 trozos y tope 1; cambia la hierba en todos y después se excava una zanja en los trozos 0 y 1. Tarda 16 llamadas en rellenarse; bastaban 2.
- **En el juego:** un mapa de 4 km tiene 16 384 trozos. Si el cierre del día cambia la hierba de todos, con un tope de 8 son 2 048 llamadas, unos 34 s a 60 fotogramas por segundo. Durante ese tiempo una zanja nueva sigue sin relleno (calculado, no medido).
- **Arreglo:** encolar solo los trozos con casillas en `_listedByChunk` o con valores en `_values` (estos, para borrar lo que ya no vale). Test antes: con tope 1, cambia la hierba en todo el mapa, se excava y se rellena en tantas llamadas como trozos tiene la zanja.

**Cerrados:**
- **S1:** `Take` apunta todas las casillas antes de juzgar. El test nuevo reproduce el escenario y la lista de trozos.
- **M1:** el corte usa la misma bisectriz que `BevelTo`. Sonda con 60 ejes al azar de tres tramos (giros de hasta 149°, anchos de 2 a 12 m): en 1 555 260 muestras, el signo del campo coincide siempre con los polígonos de `StrokeBand` (tolerancia de 25 mm).
- **M2:** el tope y la cola funcionan y lo pendiente sale en las llamadas siguientes; M3 salió de aquí.
- **m1:** comentario corregido y test con dos fondos. **m2:** dos tests, uno por rama.
- **Filtro:** `comprobar-historia -Rama`, sin problemas; `comprobar-deuda -Rama`, solo la CARPETA ajena TD-479. Cada arreglo de comportamiento tiene su test en un commit anterior. No he repetido la batería ni he pasado `comprobar-antes-de-revisar`; la ficha tampoco dice que se haya pasado tras los arreglos.

Lo que sigue es la primera revisión, sobre `aac4a785b`; sus números de línea son de ese commit.

## Serio
**S1. Cualquier excavación, aunque sea lejos, hace que vuelvan a valer formas anuladas** (`DugField.cs:60-72`, `:179`, `:195-196`).
- **Causa:** `Take` vacía `_lastOrderOfCell` y juzga cada forma en el mismo bucle que lo rellena. Al juzgar el encargo N solo están apuntadas las casillas de los encargos hasta N, así que `shape.Order >= last` siempre se cumple y la «Regla para la 003» no actúa en `Take`. Solo la aplica después `Update`, y solo en los trozos cuyo relieve acaba de cambiar.
- **Escenario comprobado:** zanja de 12 m rellenada y vuelta a excavar con 4 m; en (30, 22) da −2 000 mm, correcto. Se excava otra zanja a unos 115 m. `Update` devuelve los trozos `0,1,4,5,15` en vez de `15`, y (30, 22) pasa a −6 000: la zanja se vuelve a ver de 12 m hasta que cambie el relieve de ese trozo. Pasa con cada corte terminado del mapa.
- **También incumple** «solo las teselas afectadas»: rehace cuatro teselas que no tocaba.
- **Por qué no lo ven los tests:** `Excavate` publica el relieve antes de `Take`, y el `Update` siguiente vuelve a juzgar los mismos trozos.
- **Arreglo:** dos pasadas en `Take`: primero todas las `Cells`, luego juzgar. Tests: el escenario de arriba (distancia y lista de trozos) y `Take` sin cambio de relieve a la vez.

## Medios
**M1. En los quiebros el campo sale redondo y la banda va en bisel** (`DugShape.cs:75`).
- La distancia es a la cuerda con extremo redondo. `StrokeBand` (lo que se excava y el contorno que se dibuja) cierra el quiebro con un triángulo (`BevelTo`).
- **Comprobado:** zanja de 8 m con quiebro de 90°. En la diagonal exterior el borde del campo cae a unos 4 m del eje y el del bisel a 2,83 m. Los puntos (32, 42) y (32,5, 42,5) dan −1 172 y −464 mm y sus casillas no están excavadas. Son 1,17 m de más; con el ancho máximo (20 m) serían 2,9 m.
- El criterio 1 pide la distancia al borde dibujado. La ficha solo explica los extremos del eje, no los quiebros, y ningún test tiene un quiebro en ángulo.
- **Arreglo:** recortar por el bisel en la junta exterior, con test a 90°. Las juntas de un arco muestreado apenas cambian.

**M2. `UndugGround` rellena todo el mapa en un fotograma al cerrar el día** (`UndugGround.cs:43-47`, `:62`, `:114-123`).
- `HerbaceousPublisher` envía al cerrar el día todos los trozos cuya hierba ha cambiado. Cada uno, y sus vecinos, vuelve a calcular `Covers` y la búsqueda de 17 × 17 de cada casilla excavada.
- **Medido** con 400 zanjas de 200 m (81 600 casillas, mapa de 2 048 × 2 048) y todos los trozos marcados: 414–431 ms. Un solo trozo: 0,3–1,3 ms. Es el caso peor; crece con lo excavado (unos 5 µs por casilla).
- El `[PREGUNTA]` del tope por fotograma de la ficha 003 solo habla de `DugField.Update`.
- **Arreglo:** cola de trozos pendientes con tope por llamada, que llega como parámetro igual que el radio, y test de que lo pendiente sale en las llamadas siguientes.

## Menores
**m1. Dos teselas vecinas no repiten el fondo en su borde** (`DugFieldTile.cs:98-117`).
- El resumen de la clase dice que repiten las mismas muestras. Donde no llega ninguna forma, el fondo es el más alto de *cada* tesela, así que difiere. Comprobado con dos zanjas de fondos distintos: 37 muestras del borde, todas a 6 000 mm de distancia.
- Con el sombreador del spike apenas se vería, porque ahí el talud ya está en el margen; por eso es menor.
- El test del borde solo compara distancias y usa una sola zanja.
- **Arreglo:** un fondo de relleno que no dependa de la tesela, o corregir el comentario y explicar por qué no importa; test con dos fondos.

**m2. Faltan tests del talud en `Covers`** (`DugField.cs:146-153`).
- No se prueba el talud junto a una forma ya rellenada, ni el que volvió a excavar un encargo posterior sin forma (un camino). Son las dos ramas que distinguen «último encargo» y `isFilled`. Leídas, parecen correctas.

## Mirado y correcto
- **Regla de la 002:** la condición de `Judge` es la correcta (última entrada que tiene la casilla y las posteriores; sin entrada, todas; suelo en la cota del fondo). Falla solo el momento en que se aplica (S1). El orden por id ascendente lo garantiza `ExcavationsToPublish`.
- **`Covers` y talud:** una casilla de banda sigue a cualquier forma que valga; una de talud, solo al último encargo que la excavó y a no más del margen.
- **Arcos:** mismo muestreo que la simulación (`ArcSampling`) y misma banda. Las distancias se comprueban en su test.
- **Teselas:** 65 × 65 muestras, distancias iguales en el borde común. `MarkAround` cubre el margen más dos casillas.
- **`Judge` recorre todas las bandas:** es asumible. Con 81 600 casillas, `Take` tarda 1,2–1,8 ms por corte y `Update` con un trozo 0,5 ms. `Covers` cuesta unos 4,5 µs por casilla con 400 formas y crece con su número.
- **Carga de una partida así:** 0,14 s de `Take`, 0,69 s de `DugField.Update` y 0,68 s de `UndugGround.Update`, de una vez. Lo primero ya está en el `[PREGUNTA]` de la 003; el tope de M2 cubre lo segundo.
- **Radio de búsqueda:** con el ancho máximo de 20 m y radio 8, el centro de una zanja siempre encuentra lados. En varias zanjas anchas pegadas puede no encontrarlos y la casilla queda como está, ya al fondo.
- **Nada llama a las clases nuevas:** fuera de sus propios archivos no hay ninguna referencia en `src/` ni `tools/`. En pantalla no cambia nada.
- **Capas:** sin Godot; `ExcavationShape` en la lista de tipos permitidos está justificada.

## Filtro sin modelo
- `comprobar-historia -Rama`: 2 historias, sin problemas. `comprobar-deuda -Rama`: ninguna EXACTA; una CARPETA ajena (TD-479).
- `comprobar-premisas`: sin hallazgos, pero lo pasé en este worktree, que no tiene el código nuevo. En el código nuevo no he visto al leerlo Godot, fecha, azar ni `GetHashCode`.
- `comprobar-antes-de-revisar` no lo he pasado; toca repetirlo tras los arreglos.
- Orden de commits correcto: test antes que implementación en las dos historias.

## Notas
- El **Fallo inicial** de las dos fichas es `NotImplementedException`, no una aserción (práctica 7 de épica). El script lo acepta y ya no se puede rehacer; en los arreglos, que falle la aserción.
- Para la principal: la tabla de la épica sigue diciendo `Lista` en 003 y 004.

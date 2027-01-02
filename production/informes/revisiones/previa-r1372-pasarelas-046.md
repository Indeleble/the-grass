# Revisión previa: r1372-pasarelas-046 (caminos 046)

> Revisión independiente de solo lectura, sesión `r1383-revision-046`, 2027-01-02. Segunda ronda: diff `main...sesion/r1372-pasarelas-046`, sobre todo lo posterior a `67abfdbe8`. La primera fue de `r1375-revision-046` (2027-01-01; su texto está en el historial de este archivo).

Veredicto: CON DEFECTOS
Hallazgos abiertos: 4
Deuda solucionable pendiente: 0
Commit revisado: b9eeea2c3

El código hace lo que promete y no le he encontrado fallos: el segundo camino ya no se pierde, y el orden, el guardado y las cancelaciones no cambian el resultado. Los cuatro hallazgos son de la ficha y de un test. El primero importa porque el usuario decidiría la `[PREGUNTA]` con un alcance equivocado.

## Primera ronda
M1 (segundos caminos perdidos), m1 (cifras del escalón) y m2 (TD-497): cerrados.

## Cómo se ha medido
Sonda temporal fuera del repositorio, con las órdenes de la sesión, sobre `main`, `67abfdbe8` y la rama. 180 casos: tableros de 4, 6 y 8 m, 4 posiciones, 3 direcciones y 5 laderas (0, 10 y 20 % a lo largo; 10 y 20 % también de través).

## Hallazgos

### N1 (medio, abierto): la excepción a la regla 4 abarca más de lo que dice la ficha
Ficha, línea 62. La excepción hace falta: en pausa, ninguna de las dos vistas previas sabe de la otra orden, así que no basta con aplicarla cuando ya hay obra en el otro extremo. Pero la ficha no dice bien su alcance:
- **Longitud:** no es «hasta unos 18 m». Llega a 19,25 m alineada, 20,75 m a 15°, 23,5 m a 30° y 27,75 m a 45° (`AccessRamp.cs:35`, 4 celdas por eje).
- **Cuánto queda sin comparar** del trabajo que se muestra, en un camino de 16 m, con la preparación de acopios que ya se excluía: de media entre el 48 y el 62 % según tablero y ladera, y hasta el 73 %. En `main`: 0 % en llano, 12-18 % de media en ladera y 31 % como máximo.
- **Cuándo:** en todo camino que sale de una pasarela así, aunque en el otro extremo no haya ninguno (`AccessRamp.cs:625`).
- **Consecuencia:** si otra obra cambia el terreno de esas celdas entre la vista previa y la orden, el camino se acepta con otro trabajo sin avisar. Clases y motivos sí se comparan.

**Arreglo:** poner estas cifras en la `[PREGUNTA]`. La decide el usuario.

### N2 (menor, abierto): la tierra compartida se cobra dos veces, y la ficha no da cifras
Dando las dos órdenes en pausa, la suma de sus trabajos supera a la de un solo plano con los dos caminos:

| Tablero | Media | Máximo |
|---|---|---|
| 4 m | 3,7 % | 23,5 % |
| 6 m | 1,5 % | 13,8 % |
| 8 m | 0,3 % | 6,0 % |

En `main` es 0 en los casos que se construyen. El relleno pedido se repite igual (hasta 27 % con 4 m). Hoy no se gasta de más: cada celda solo recibe lo que le falta (`ApplySegmentHandler.LeftToGo`). Pero el trabajo de la segunda orden queda fijado al crearla, y los colonos lo harían dos veces.
**Arreglo:** poner las cifras en la ficha y ampliar «Sin efecto hoy, a vigilar» (línea 64) al trabajo, con la historia en que los colonos hagan las obras como disparador.

### N3 (menor, abierto): se pierden algunos segundos caminos en el mismo extremo
Con la primera obra hecha, en 360 casos (segundo camino a 45° o 90°), `main` construye 174 y la rama 169: se pierden 23 y se ganan 18. Viene de la primera versión; lo posterior a `67abfdbe8` no lo cambia. Ejemplo: tablero de 4 m, extremo en 25 000/33 000, dirección 866/500, caída del 10 %, segundo camino a 45°. No incumple CA-H046-3, que habla de un camino por extremo, pero la ficha no lo dice.
**Arreglo:** ponerlo en la ficha. Destino: caminos 042d, cuyos criterios 6 y 9 tratan este caso; la principal añade allí la cifra de partida.

### N4 (menor, abierto): CA-H046-2 está marcado sin excepción, y ningún test la fija
El criterio dice «en ningún punto», pero la línea 63 de la ficha admite hasta 4 mm de tierra sobre el tablero (4 m, 20 % de través, en pausa). El test no mide los bordes con esa caída (`FootbridgeAsDrawnTests.cs:209`), así que podría crecer sin que nada avise. Los 4 mm son de la ficha: no los he medido.
**Arreglo:** citar la excepción en CA-H046-2 y comprobar en ese test que la tierra no pasa del tablero más de un límite menor que los 10 mm que sube el dibujo.

## Lo que se pidió mirar
- **Determinismo:** en los 180 casos, el suelo final es idéntico dando antes el extremo alto o el bajo. Las celdas compartidas dependen solo de la geometría y van ordenadas. `comprobar-premisas.ps1`: limpio. SimCli `--seed 1 --days 1`: día 1 12:00 = `535b9d6f9013378b`, sin cambio (esa partida no construye pasarelas).
- **Vista previa y orden:** mismo código. La rama prueba que la vista sobre la captura y sobre el estado dan la misma huella. En mis casos, ninguna de las dos órdenes en pausa se rechaza.
- **Cancelar o borrar una:** dando las dos órdenes y el borrado en el mismo paso, el suelo queda idéntico al de construir solo la otra (360 de 360). Borrando 0, 1 o 30 pasos después no queda ninguna obra a medias ni crece el escalón del otro extremo; lo ya excavado se queda, como en `main`.
- **Guardado a medias:** guardar y cargar entre las dos órdenes, o con las dos dadas, da el mismo hash, la misma vista previa y el mismo resultado (180 casos, guardando en dos momentos).
- **Un solo plano frente a dos órdenes:** el suelo puede diferir (32 de 180 casos, hasta 1,17 m). La diferencia entre un plano y dos obras seguidas ya existía en `main` (hasta 0,77 m). No he mirado en qué celdas.

## Tests que cambian
`comprobar-tests-aflojados.ps1` solo avisa de la línea base de tamaños, que baja (780 a 778 y 39 a 33). Neto: 11 aserciones y 38 casos más. La excepción de 4 m con 20 % de través un paso después está explicada en el test y en la ficha.

## Pruebas pasadas en el commit revisado (Release)
`Roads` y `Architecture` enteras, y las rápidas de `Terraforming` y `Session`: 4330 pasan, 0 fallan, 1 saltada (ajena). Build sin warnings. `comprobar-historia.ps1` y `validar-docs.ps1`: sin problemas. No he repetido las lentas de `Terraforming`, `Session` y `SimCli`, que la ficha da en verde.

## Apuntado, no es hallazgo
- CA-H046-4: captura del extremo alto, que revisa el usuario.
- La `[PREGUNTA]` de la regla 4, una vez corregida (N1).
- Reserva doble de tierra: sin efecto hasta que las obras reserven (`ReserveEarth.cs`); el disparador está en la ficha.
- TD-497 (EXACTA, esfuerzo M): ya tiene historia, herramientas-de-trazado 090.
- Conflicto con `main` solo en la ficha 042d: vale borrar la nota CA-H042d-10, porque la rama ya lo cumple.

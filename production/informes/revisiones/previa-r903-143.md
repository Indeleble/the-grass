# Revisión previa de `sesion/r903-143` (herramientas 143)

Fecha: 2026-12-27 · Primera ronda: r909-previa-r903 (`ba76439ce`..`7efddce04`) · Repaso: r911-repaso-r903 (`c7de14a19`..`cbcb1ffa1`, 4 commits)

Veredicto: CON DEFECTOS
Hallazgos abiertos: 2
Deuda solucionable pendiente: 0

M1 y M2 están arreglados en sus escenarios. El arreglo de M1 (que propuso la primera ronda) abre un caso nuevo, M4, y la decisión de CA-7 está escrita como más estrecha de lo que es, m5.

## Cómo se ha comprobado
- Sin compilar (lo pide el encargo). El verde es el que anota la ficha: `NodeMergeTests` 82, `Roads` y rápidas de la solución, con `main` fusionada (`4a4bebcf2`).
- `comprobar-historia.ps1 -Rama`: sin problemas. `git merge-tree` con `main`: sin conflictos. Test antes que los arreglos: sí.
- La geometría se ha calculado con una copia en Python de `MergeAt`, `JointOf`, `NodeSide`, `AxisBranch.Of` y `SharedArc.Holds`. Reproduce M1 y M2 ya arreglados. M4 y m5 salen de ella: falta verlos fallar en C#.

## Hallazgos de la primera ronda
- **M1 · medio · cerrado.** Tras una unión se repasan los dos extremos del tramo unido, y los que no pidió el comando solo se unen como arco. Su escenario deja un tramo en los dos órdenes. El bucle termina: cada vuelta quita un nodo.
- **M2 · medio · cerrado.** `HasChord` limita la flecha de cada cuerda a 13 mm. El caso de la previa ya no se une, y en 24.000 esquinas al azar de 4° a 25° (lado corto de 4 a 5 m; el otro de 20, 60, 150 y 300 m) no hay ninguna unión falsa.
- **m3 · menor · cerrado** en CA-4, paso 4, y en las excepciones de modo y sentido de CA-7. Lo que falta de CA-7 pasa a m5.

## Hallazgos abiertos

### M4 · medio · el repaso de extremos quita el nodo entre un recto corto y una curva, que nadie ha tocado
- `src/Simulation/Roads/NodeMerge.cs:46-59` (`MergeOne`) y `SharedArc.KeepTo`. Un recto de longitud a, tangente a un arco de radio R, acaba a a²/2R del arco. Si son 10 mm o menos, pasa por ser parte de él.
- Escenario: recto de (160000, 200000) a N=(200000, 200000); curva desde N de 1 km de radio, 8 cuerdas de 8 m, hacia +Z; una T en el recto en Q=(197000, 200000) y otra en la curva en P=(231995, 200512). Nadie toca N.
  - Borrar P y después Q: N desaparece y quedan 160000-**Q** y **Q**-final de la curva. Q ya no se une.
  - Borrar Q y después P, o los dos a la vez: quedan 160000-**N** y **N**-final, que es lo correcto.
- Sin T en el recto también pasa: un recto suelto de 3 m antes de la curva queda dentro de ella al borrar P.
- Alcance calculado: con el lado recto de 2,1 m (el mínimo entre nodos es 2 m), algunas orientaciones desde 200 m de radio y todas desde 300 m; con 3 m, desde 400 y 600 m; con 4,4 m, a 1 km.
- Incumple CA-4 (el nodo entre recto y curva se queda y la curva se borra sola) y CA-7. Antes de `af0311dc7` no pasaba: N no se miraba.
- Arreglo: en un nodo que no pidió el comando, exigir que el extremo del lado de dos vértices no quede **por fuera** del arco más que el redondeo (3 mm). El corte a media cuerda cae siempre por dentro y el recto tangente siempre por fuera, así que M1 sigue arreglado (comprobado en su escenario). Eso lo reduce, no lo elimina: con 2,1 m aún pasa a veces a 400 m y casi siempre desde 600 m; con 3 m, a veces desde 600 m. Para acotarlo más, medir contra el arco ajustado solo con los vértices del otro lado. Lo que quede por debajo del redondeo se escribe como excepción en CA-4 y CA-7.
- Test antes: ese escenario en los dos órdenes y en un comando, y el recto suelto de 3 m.

### m5 · menor · CA-7 y su `[PREGUNTA]` dicen que el orden solo cuenta en un recto con quiebro, y no es así
La frase «en una curva el eje y los nodos no dependen del orden» es falsa, aparte de M4:
1. **S o dos radios (CA-4, paso 4).** Con T en N y a una cuerda a cada lado (Q y P): si se borra primero la de N, N se une y **se quedan Q y P** para siempre; si se borran antes Q y P, se queda solo N. En una S pasa en todas las orientaciones probadas (radios de 100 y 100, 150 o 250 m, y de 300 y 300 m). También al borrar las tres en un comando cuando N tiene el id menor. Por eso «se pierde poder borrar cada curva sola» se queda corto: sobran dos nodos y los límites de las curvas se mueven una cuerda.
2. **Recto y curva con una T a media primera cuerda.** Mismo efecto con 600 m (cuerdas de 5 mm de flecha) y 1 km (3 y 5 mm). El paso 4 no lo cita: habla de T en las dos curvas.
3. **El propio recto.** El texto da un solo sentido («se queda si algún lado tiene dos vértices»). También ocurre el contrario: quiebro de 0,1° con lados de 50 m y otra T a 2,1 m; si se borra primero la del quiebro, se une (los extremos están cerca y N queda a menos de 10 mm de su recta); si se borra después, se queda.

Arreglo: escribir los tres casos en CA-7, en CA-4 (paso 4) y en la `[PREGUNTA]`. Basta el texto: ver el juicio siguiente.

## Juicio de la decisión de CA-7
**La regla es aceptable; su descripción, no.** No volver a mirar un nodo de recto con quiebro suave es correcto: la red no guarda si alguien lo puso con un clic, y unirlo al repasar quitaría nodos que el jugador no ha tocado (`TheNodesOfClicksBesideAMerge_Stay` lo guarda). El resultado es determinista, el trazado no cambia y lo peor es un nodo de más o de menos. Los casos 1 y 2 de m5 tienen la misma causa: con cuerdas (TD-495) no se distingue un recto de una curva. Se aceptan igual si están escritos. M4 no entra en esta decisión, porque quita un nodo que puso el trazado.

## Las otras `[PREGUNTA]`
- Extremos de las ramas, recto en diagonal a 3 mm y repaso mientras alguno se una: correctas.
- Que se una el nodo entre dos arcos iguales y tangentes ya en cuerdas: correcta, son un solo arco.

## Determinismo, guardado y hash
- `SortedSet` por id y `asked` solo para consultar; sin azar ni reloj; la raíz sigue en `DetMath`. Sin columnas nuevas.
- El hash solo cambia tras borrar o cancelar. Según la ficha, SimCli sigue en `1622e6deff71784a` (día 1, 12:00) y `1ba03d3a9faf04ae` (24:00). No hace falta renovar la línea base.

## Deuda
- TD-465 (EXACTA, filas muertas): no se puede pagar aquí; su destino es caminos 035, bloqueada por la 032. Esta historia añade dos filas muertas por unión.
- TD-495 (CARPETA, cuerdas en vez de arcos): causa de fondo de M4, m5 y la S. La rama no la introduce; la principal debe añadir esta consecuencia a su entrada.

## Para la principal
- M4 cambia lógica de `src/Simulation`: vía normal, no la corta. m5 es solo texto y puede ir en la misma ronda.
- La 133 sigue pendiente: el jugador no llega hoy a estos casos. La 138 depende de esta: que espere a que quede limpia.

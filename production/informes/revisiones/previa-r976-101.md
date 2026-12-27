# Revisión previa: `sesion/r976-101` (historias 101 y 101b)

Primera pasada: r984, 2026-12-27, punta `68553df14` (historia 101). Repaso: r988, 2026-12-27, `68553df14..5cdf1e418` (historia 101b: `PlanPieceMesh`, `PlanRefinement` y sus tests). Los dos de solo lectura, sin compilar ni pasar tests: build y baterías son los que declara la ficha. `comprobar-deuda.ps1`: nada.

Veredicto: CON DEFECTOS
Hallazgos abiertos: 3
Deuda solucionable pendiente: 3

El algoritmo es correcto y H1 está cerrado. Falta acotarlo: el coste en áreas grandes, el refinado en el hilo principal y un tope que impida otro proceso de 78 GB.

## Hallazgos abiertos
**H2 · medio · el coste de un área grande no está acotado y se repite con cada movimiento del cursor.**
- **Dónde**: `PlanPieceMesh.cs:239-242` refina siempre al paso de 1 m. `PlanMeshCache` (`:121-137`) solo guarda las orejas, así que el refinado se repite para todas las piezas en cada trabajo.
- **Escenario**: el fantasma de un área es la forma entera cerrada hasta el cursor (`TrenchMarks.cs:69`). Al trazar una de 100 × 100 m, cada movimiento pide otra malla de unos 220 ms (cifra de la ficha, de la prueba entera), más del doble del objetivo de 100 ms de ADR-0016 D7.
- **También en el fotograma**: esa malla tiene unos 48 000 triángulos (contados con una copia del algoritmo; antes, unos 400). `PlanDrawing.DrawSurface` sube cada índice con su `HeightAt` en el hilo principal: unos 144 000 vértices por redibujo. No está medido.
- **¿Se puede ahora? Sí, y hacen falta las dos cosas**:
  1. *Acotar*: paso interior que crezca con el área de la pieza a partir de un tope de triángulos. El contorno sigue a 1 m, así que no aparecen grietas. Es lo único que sirve para el fantasma, cuya forma cambia cada vez.
  2. *Guardar*: el refinado depende solo del anillo y del paso; cabe en `PlanMeshCache` como posiciones del anillo más puntos nuevos. Evita repetirlo cuando solo llega la clase o cambia otra pieza.
- **Test**: tope de triángulos en un área de 100 × 100 m (hoy `ALargeArea_HasAFewTrianglesPerSquareMetre` exige al menos 2 por m², habrá que cambiarlo) y un caso lento de tiempo como los de `PlanTriangulationSpeedTests`. Hoy ningún test vigila los 220 ms.

**H3 · medio · las marcas de Editar refinan en el hilo principal, y a veces para nada.**
- **Dónde**: `RoadEditMarksDrawing.cs:259` llama a `PlanPieceMesh.Of` en el fotograma, sin caché ni hilo. Desde la 101b, esa llamada también refina.
- **Escenario**: `_highlighted` no tiene relleno (`fill` nulo) y sus triángulos se tiran, pero se refinan cada vez que cambia el camino bajo el cursor. Las tres capas con contorno lo repiten en cada paso de zoom (`Widen`).
- **Arreglo**: `EarsOnly` en la capa sin relleno; en las demás, no recalcular la malla al cambiar solo la escala. Revisar de paso el comentario de `:260-262` («with vertices only at its edges»): para el relleno ya no es cierto.

**H4 · medio · el bucle que parte lados no tiene tope ni mira la cancelación.**
- **Dónde**: `PlanRefinement.cs:48-52`. La única protección es `ears.Complete` (`PlanPieceMesh.cs:239`).
- **Qué se sabe**: el giro de lados (`:147`) sí termina siempre: solo gira con caras bien orientadas y cada giro baja una cantidad que no puede bajar sin fin. Para partir lados no hay demostración, solo pruebas.
- **Prueba hecha**: copia del algoritmo en un script temporal, con unas 9 300 piezas cortadas enteras (estrellas, bandas de 1 mm a 20 m, astillas, vértices casi repetidos, contornos al azar). Ninguna se disparó; como mucho, unos 2,5 puntos nuevos por cada m² (o cuadrado del paso) y vértice del contorno. Forzando piezas incompletas, muchas superaron el tope del script: la guarda actual es necesaria.
- **Por qué cuenta**: si aparece un caso no previsto, el juego agota la memoria, y la cancelación solo se mira entre piezas.
- **Arreglo**: tope de puntos por pieza, proporcional al área más el contorno y con holgura sobre 2,5. Al pasarlo, deshacer lo añadido, dejar las orejas y dar `Failure`. Mirar también la cancelación dentro del bucle. Test del tope con una pieza incompleta forzada.

Los tres caben en una ronda sobre la misma rama: `PlanPieceMesh.cs`, `PlanRefinement.cs` y `RoadEditMarksDrawing.cs`. Es lógica nueva: no vale la vía corta.

## Cerrado
- **H1 (r984, medio)**, faltaban trozos de relleno donde el terreno es convexo: cerrado por `c3169cc91`. Abierta la `03` repetida: todas las bandas salen llenas, también la ensanchada y la de arriba junto a la orilla, que antes tenían los huecos. Un solo tono en los cruces y contorno entero. Es también el m6 de `previa-r464-caminos-040.md`.

## Comprobado y sin hallazgo (101b)
- **Grietas entre piezas**: no las hay. Un lado del contorno tiene cara a un solo lado, y así ni se parte ni se gira; las caras se vacían en cada pieza y los puntos del contorno se comparten por índice. Dentro de la pieza, cada punto nuevo se une a las dos caras del lado. Lo cubre `TheInside_IsPartitionedWithoutOverlapsNorHangingVertices` en cuatro formas.
- **Piezas no simples**: se quedan en sus orejas y avisan con `Failure`, con test.
- **Enteros**: los productos caben en 64 bits y el del círculo va en 128.
- **«feat sin test antes»**: falso aviso para la 101b, cuyos `test(...)` `45940cc16` y `b50794fb0` van antes de `c3169cc91`, con el fallo por aserción en la ficha. Lo provoca `d4a20e22f` (101), que es dibujo puro. Se puede integrar con `-SinEvidencias`, según el permiso ya dado para dibujo puro.

## Comprobado en la 101 (r984, sigue valiendo)
Un solo tono en cruces y bandas; sombreador equivalente al material anterior; ensanchado y atenuado; prioridades de dibujo; gana la clase más grave; fantasma con la misma plantilla que el plano; caminos con capturas idénticas; `Redraw` y `AskForTheMesh` sin cambios. `04`, `05` y `08` son anteriores a `b024db47b` y a la 101b: valen para lo que enseñan (orden y clase), no para el relleno.

## Capturas para el usuario (móvil, 2 como mucho)
1. `03-despues-zanjas.png`: el relleno llega entero junto a la orilla y los cruces tienen un solo tono; las líneas de dentro están admitidas. Repetirla si el arreglo de H2 cambia el paso en bandas de este tamaño.
2. `05-despues-cruce-con-no-construible-forzada.png`: en el cruce manda el rayado rojo. Decirle que la clase está forzada.

## Para la principal
- Retomar r976 con H2, H3 y H4; después, repaso solo de ese cambio.
- Al integrar: la 101 a `Implementada` en la tabla de la épica (`herramientas-de-trazado.md:172`, hoy `Lista`), añadir la fila de la 101b y anotar el m6 de r464 como cerrado en `hallazgos-abiertos.md`.

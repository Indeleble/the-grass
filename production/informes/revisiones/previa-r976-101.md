# Revisión previa: `sesion/r976-101` (historias 101 y 101b)

Primera pasada: r984, 2026-12-27, punta `68553df14` (historia 101). Repaso: r988, 2026-12-27, `68553df14..5cdf1e418` (historia 101b: `PlanPieceMesh`, `PlanRefinement` y sus tests). Segundo repaso: r990, 2026-12-27, `3d40698eb..d71340d49` (arreglos de H2, H3 y H4). Los tres de solo lectura, sin compilar ni pasar tests: build, baterías y tiempos son los que declara la ficha. `comprobar-deuda.ps1`: nada.

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

H1, H2, H3 y H4 están cerrados y los arreglos no traen defectos nuevos.

## Cerrado
- **H2 (r988, medio)**, coste de un área grande sin acotar: cerrado por `ca86bc697`.
  - *Acotado*: desde unos 2 000 m² el paso interior crece con el área (`PlanFill.Refined`), con techo de unos 10 000 triángulos por pieza más el contorno, que sigue a 1 m: no se abren grietas. Con test en 100 × 100 y 300 × 300 m, y caso lento de menos de 100 ms (antes, 111 ms).
  - *Guardado*: `PlanMeshCache` guarda orejas y refinado por anillo, y rehace el refinado si cambia el paso. Con test.
- **H3 (r988, medio)**, marcas de Editar: cerrado por `3053e3102`. La capa sin relleno usa `EarsOnly`; al cambiar la escala se reutiliza `_pieces`, que solo se rehace en `Draw` junto con `_drawn`. Comentario corregido. Dibujo puro, sin test.
- **H4 (r988, medio)**, bucle sin tope ni cancelación: cerrado por `b97970411`. Tope de 8 puntos por cuadrado del paso y por vértice del contorno (lo visto no pasaba de 2,5). Al pasarlo quita los puntos añadidos, deja las orejas y da `Failure`. La cancelación se mira en cada lado. Con tests del tope dado, del tope propio en un caso que no terminaba nunca y de la cancelación.
- **H1 (r984, medio)**, faltaban trozos de relleno donde el terreno es convexo: cerrado por `c3169cc91`. Abierta la `03` repetida: todas las bandas salen llenas, también la ensanchada y la de arriba junto a la orilla, que antes tenían los huecos. Un solo tono en los cruces y contorno entero. Es también el m6 de `previa-r464-caminos-040.md`.

## Comprobado y sin hallazgo (101b)
- **Grietas entre piezas**: no las hay. Un lado del contorno tiene cara a un solo lado, y así ni se parte ni se gira; las caras se vacían en cada pieza y los puntos del contorno se comparten por índice. Dentro de la pieza, cada punto nuevo se une a las dos caras del lado. Lo cubre `TheInside_IsPartitionedWithoutOverlapsNorHangingVertices` en cuatro formas.
- **Piezas no simples**: se quedan en sus orejas y avisan con `Failure`, con test.
- **Enteros**: los productos caben en 64 bits y el del círculo va en 128.
- **«feat sin test antes»**: falso aviso para la 101b, cuyos `test(...)` `45940cc16` y `b50794fb0` van antes de `c3169cc91`, con el fallo por aserción en la ficha. Lo provoca `d4a20e22f` (101), que es dibujo puro. Se puede integrar con `-SinEvidencias`, según el permiso ya dado para dibujo puro.

## Comprobado en la 101 (r984, sigue valiendo)
Un solo tono en cruces y bandas; sombreador equivalente al material anterior; ensanchado y atenuado; prioridades de dibujo; gana la clase más grave; fantasma con la misma plantilla que el plano; caminos con capturas idénticas; `Redraw` y `AskForTheMesh` sin cambios. `04`, `05` y `08` son anteriores a `b024db47b` y a la 101b: valen para lo que enseñan (orden y clase), no para el relleno.

## Comprobado y sin hallazgo (segundo repaso)
- **Índices**: `PlanMeshBuilder.Add` traduce bien las posiciones del anillo y las de los puntos nuevos, también cuando el refinado viene de la caché.
- **Orden de los commits**: `2be457217` y `ccc506bbf` (tests) van antes que sus arreglos, con el fallo por aserción en la ficha.

## Límites conocidos (no son defectos)
- En piezas de más de 2 000 m² el relleno sigue el relieve con menos detalle (paso de unos 2,2 m en 100 × 100 m y 6,7 m en 300 × 300 m): en terreno muy convexo podría volver a taparse algún trozo por dentro. Es el precio del techo que pidió H2 y la ficha lo recoge en sus criterios. No hay captura de un área así.
- El techo es por pieza, no por plano. La subida de la malla en el fotograma sigue sin medir: necesita una medida en reposo.

## Capturas para el usuario
- `03-despues-zanjas.png`: la ficha la da por aceptada el 2026-12-27. No hace falta repetirla: según la ficha, sus piezas son mucho menores de 2 000 m², y ahí la malla no cambia.
- `05-despues-cruce-con-no-construible-forzada.png`: pendiente. En el cruce manda el rayado rojo. Decirle que la clase está forzada.

## Para la principal
- Al integrar: la 101 a `Implementada` en la tabla de la épica (`herramientas-de-trazado.md:172`, `Lista` en el repaso anterior), añadir la fila de la 101b y anotar el m6 de r464 como cerrado en `hallazgos-abiertos.md`.
- La sección `## Revisión de código` de la 101b sigue en «Pendiente»: citar este informe.

# Revisión previa: r1331-muro-rotulo (herramientas-de-trazado 161)

> Primera pasada: `r1332-revision-161`, hasta `e6dd91988` · Repaso: `r1336-repaso-161`, independiente, `e6dd91988...33fe4f353` · 2027-01-01

Veredicto: CON DEFECTOS
Hallazgos abiertos: 2
Deuda solucionable pendiente: 1
Commit revisado: 33fe4f353a97a270827f90401eec9ab7d065c545

Los hallazgos 1, 3, 4 y 5 están cerrados. El 2 solo lo está a medias: una pasarela visible sigue perdiendo ante el muro según desde dónde se mire. Y el nuevo resaltado se aparta de la especificación aprobada sin el sí del usuario.

## Filtro
- `comprobar-antes-de-revisar`, `comprobar-historia` y `comprobar-tests-aflojados`: sin avisos. `comprobar-deuda`: solo TD-513 (CARPETA), disparador no cumplido.
- `Presentation.Tests`: 4194 rápidas y 5 lentas de `Tools` (Release), todas en verde. Las de `Simulation` no se repiten: la rama no la toca.
- Orden correcto: `a00720f5b` (test) antes que `9cb4ce31d` (arreglo). No se ha abierto el juego.

## Hallazgos abiertos
1. **[MEDIO] Supr sobre una pasarela visible marca el muro de debajo** (resto del hallazgo 2). `RoadEditInput.cs`, `AimAt`, `WallFaceAt` y `Aim.Wall`.
   - Causa: cuando el tablero tapa la cara, `Face` queda vacío, pero `Aim.Wall` recurre al suelo que hay detrás del tablero. El camino también se busca en ese suelo, no en el tablero. Solo acierta si el suelo de detrás cae bajo la misma pasarela, que es el único caso de los tests nuevos (cámara alineada con ella).
   - Escenario A, mirando a lo largo del muro: pasarela en x = 40 a 3,5 m, muro de 3 m en z = 70, cámara en (65, 30, 70,1), cursor cuyo suelo es (36,7, 70). El rayo toca antes el tablero. No se resalta nada y Supr marca el muro.
   - Escenario B, pasarela paralela al muro, en z = 73 a 3,5 m, con la cámara de los tests: con el suelo del cursor en z = 69,7 o 70,2 pasa lo mismo; también en 68,42 con 0,25 m por píxel.
   - Reproducido con 6 casos temporales, ya borrados. Antes de la rama el suelo ya decidía así; no es una regresión, pero es lo que pedía cerrar el hallazgo 2.
   - Arreglo, en el mismo archivo: si el rayo toca un tablero antes que el suelo y la cara, apuntar a ese punto del tablero (`MeetsRamp` ya da la distancia) para buscar el camino, y no buscar muro. Test antes, con A y B.
2. **[MEDIO] El resaltado contradice la regla 15 de la especificación aprobada.** `RoadEditInput.cs`, `Hover`. Detalle y salidas en la pregunta 1.

## Deuda solucionable (1)
- `RoadEditSight.cs:65`: «What a click would select» ya no es cierto sin selección. Ver la pregunta 3.

## Las tres preguntas
1. **¿Contradice la regla 15? Sí, cuando no hay nada seleccionado.** La regla dice que lo que hay bajo el cursor «se resuelve en este orden» (nodo, tramo del camino seleccionado, otro camino, pasarela) y que «se resalta antes del clic». Ahora:
   - sobre un camino se resalta un tramo, y el clic elige el camino entero;
   - junto a un nodo se resalta un tramo, y el clic elige el nodo.

   Es compatible con algo seleccionado, sobre una pasarela sola y en vacío. También cambia CA-H140-2, de una historia cerrada. La indicación de la principal no basta: un documento aprobado solo cambia con el sí explícito del usuario. Dos salidas:
   - **A (recomendada):** volver a resaltar lo que elegiría el clic, y no resaltar nada si hay una cara de muro delante. Cierra el hallazgo 1 original, cumple la regla y deja correcto el comentario de `RoadEditSight.cs`. Supr seguiría marcando solo el tramo, como antes de la rama.
   - **B:** dejarlo como está, si el usuario aprueba cambiar la regla 15 con `/propagate-design-change` antes de integrar.
2. **¿Son aceptables los tres límites de la ficha? Sí, los tres.**
   - *El tablero tapa solo con su cara superior, sin canto ni pilares:* el canto mide 15 cm y los pilares son estrechos. El error es marcar el muro al apuntar a ellos; se ve y se deshace antes de confirmar. No cubre el hallazgo 1, que ocurre sobre la cara superior.
   - *Un tramo de muro guardado sin línea no tiene cara:* se sigue borrando por el suelo, como antes.
   - *El clic puede elegir el camino tapado por un muro:* queda seleccionado a la vista y Supr actúa sobre él. Sigue como `[PREGUNTA]` para el usuario.
3. **¿Cuenta el comentario de `Highlighted`? Sí, como deuda solucionable.** Es una línea, y la deja falsa esta rama. Ser el séptimo archivo obliga a consultar, no la convierte en aceptable. Con la salida A desaparece sin tocar el archivo; con la B hay que corregirlo, y la principal autoriza el séptimo archivo.

## Cerrados de la primera pasada
- **1**: con una cara de muro delante ya no se resalta el camino tapado.
- **3**: «En cola» caduca al dejar de apuntar al muro y cuando este cae.
- **4**: el suelo rasante tapa (`TerrainPicker` sin filtro de ángulo) y se respeta el alcance de la cámara.
- **5**: 162 (5 archivos, terreno) y 162-2 (3, caminos y acequias), contados y con criterios que excluyen la barra inferior.

## Apuntado, no cuenta como pendiente
- 162 y 162-2 no caben en la rama (13 archivos en total) y quedan como historias `Lista`, por indicación de la principal. El defecto visto en la captura es de caminos: no se cierra hasta la 162-2.
- Captura de la 161, pendiente del usuario. Conviene añadir una pasarela sobre un muro vista de lado.

## Para la principal
Faltan en la épica las filas de la 162 y la 162-2. «Revisión de código» de la 161 sigue en «Pendiente»: rellenarla al aprobar.

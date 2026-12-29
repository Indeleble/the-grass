# Revisión previa: sesion/r1101-zanjas-en-el-valle (suavizado 007 y 007b, las zanjas rectas en el valle)

> **Fecha**: 2026-12-29 · **Revisor**: sesión r1102-revision-valle (solo lectura, Opus) · **Diff**: `main...sesion/r1101-zanjas-en-el-valle` (`c86f41d4a`..`31044883a`)

Veredicto: CON DEFECTOS
Hallazgos abiertos: 4
Deuda solucionable pendiente: 4

Dos medios y dos menores. La deuda solucionable son esos mismos cuatro puntos.

## Filtro sin modelo
- `comprobar-premisas`, `comprobar-deuda -Rama`, `comprobar-historia -Rama`, `validar-docs` y `git diff --check`: sin hallazgos. La batería no se ha repetido: la cita la ficha.
- **Prueba propia**: un programa desechable en Release con las clases reales de la rama y los taludes reales (`TargetSurface`). El recorte del agua se ha copiado del sombreador a C#; no se ha jugado.

## Hallazgos
1. **[MEDIO] En roca, el agua no llega al borde dibujado.** `src/Game/Water/water_surface.gdshader:47-68` (`wet_level`).
   - **Causa**: el arreglo `fc9fdb329` bajó el alcance de 9 a 4 celdas. En tierra basta, porque el talud excavado también se moja. La roca no lleva talud (90°), pero el dibujo le pone uno de 45°: sobre él, las 4 celdas pueden estar secas y el píxel se descarta.
   - **Escenario**: zanja de 2 m de honda en roca, con 1,8 m de agua. Queda una franja seca de hasta 1,10 m (2 m de ancho, recta) o 1,35 m (4 m de ancho, a 30°), donde debería haber hasta 1,4 m de agua. En grava, limo y arcilla la franja no pasa de 0,15 m.
   - Incumple «ni deja huecos en el borde» (007b). La captura 08 no lo muestra.
   - **Arreglo propuesto (sin probar)**: si las 4 celdas están secas y el campo llega, mirar un anillo más, y subir `shore_reach_cells` en una celda para conservar la garantía de los vértices. Conservar la regla de la celda seca por debajo del nivel. Captura en roca.
2. **[MEDIO] Sin ninguna zanja, cada cambio de hierba cuesta trabajo en el hilo principal.** `src/Presentation/View/UndugGround.cs:66-70` y `135`, que esta rama conecta a la partida.
   - **Causa**: `StaleChunks` mete en un `SortedSet` los 9 trozos alrededor de cada trozo cambiado, y solo después `Enqueue` descarta los que no tienen nada excavado.
   - **Escenario**: `HerbaceousPublisher` publica al cerrar cada día todos los trozos cuya hierba cambia. Con el mapa real (15.625 trozos) y todos cambiados, que es el peor caso: **40-43 ms y 610 KB en un fotograma**, con un límite de 25 ms en el percentil 99. También una vez al cargar (45 ms).
   - Incumple «sin cambios no se recalcula ni se reserva» (007) para las partidas sin zanjas.
   - **Arreglo**: recorrer los trozos con algo excavado o relleno y mirar si hay un cambio a su alrededor, no al revés. Test antes: sin zanjas y con hierba cambiada, `Frame` no reserva.
3. **[MENOR] Nadie comprueba que la hierba se vuelva a subir.** `src/Presentation/View/ValleyTerrainFeed.cs:151`. El único test del cableado (`Feed_APublicationWithSomethingDug_…`) no pasa `Greenery`: se puede borrar esa línea y todo sigue en verde. Añadir la hierba a ese test.
4. **[MENOR] La ficha 007 atribuye el corte del cruce a la simulación.** «Lo decide la simulación, no el dibujo» es incorrecto: lo cierra el dibujo (ver «Para una historia»). Corregir el texto y enlazar la historia nueva.

## Lo comprobado sin hallazgo
- **Hilos**: `ValleyDug` solo se usa en el hilo principal. De la publicación guarda matrices inmutables, nunca un búfer, y se puede usar después de `Release`.
- **Orden y réplica**: la réplica se aplica antes de `Take`. La réplica no se modifica: cámara, herramientas y muros siguen leyendo el suelo real. Las teselas van antes que las subidas de suelo y hierba.
- **Reservas por fotograma**: 0 B sin cambios, medido. El problema es solo el hallazgo 2.
- **Carga de partida**: el primer dibujo usa el suelo real y los fotogramas siguientes ponen las teselas. No queda ningún trozo relleno sin su tesela; si no cabe, se ve el suelo real.
- **Lámina**: `ShareDug` copia los 7 uniformes una vez. Es válido, porque las texturas se actualizan sin cambiar de objeto y el terreno se construye una vez por partida.
- **Partidas sin zanjas, dibujo**: el sombreador del agua sale en la primera lectura de la indirección y el resto no cambia. El campo del terreno pasa a `dug_field.gdshaderinc` sin cambios.
- **Otros arreglos tras el especialista**: la zanja seca junto a agua, la mezcla en el borde y el error de `ShareDug` son correctos por lectura. El único que rompe algo es el del alcance (hallazgo 1).

## Los tres reclamos que faltaron
`GreeneryFeedTests`, `ValleyRoadFieldTests` y `ValleyTerrainFeedTests` se tocaron sin reclamar. Los tres cambios (2-4 líneas) solo implementan el método nuevo `ITerrainDraw.Redraw` en sus dobles; sin ellos no compila. Ninguna otra sesión los tiene reclamados y no cambian ninguna aserción. No es un defecto del código, pero la principal debe añadirlos al reclamo antes de los arreglos.

## Para una historia: el corte junto al cruce (no cuenta como hallazgo de esta rama)
**La simulación no deja un tapón.** Tras las dos zanjas, ninguna celda de la banda de la segunda queda por encima de su fondo. La causa es doble:
1. **El aviso.** `Dig` (`TerraformingPlanEvaluator.cs:347-350`) cuenta como «sin excavar» toda celda que ya está a la cota del fondo o por debajo. Junto a la primera zanja, esas celdas son las del cruce y las de **su talud**, que ya había bajado más que el segundo fondo.
2. **El corte que se ve.** `DugHistory.HoldsBelow` (`DugHistory.cs:76-91`) solo admite una celda más honda si está en la **banda** de otra zanja y a su cota. La del talud no lo está, así que la segunda forma no vale ahí. `DugField.Covers` la da por talud de la primera y se dibuja rellena hasta el terreno: se ve tierra donde la simulación tiene un hueco.

**Medido** (bandas de 2 m, primera de 2 m de honda, segunda de 1 m):

| Suelo | Aviso | De ello, talud | Eje dibujado cerrado |
|---|---|---|---|
| Grava | 20 m² | 16 m² | 1,9 m |
| Limo | 20 m² | 16 m² | 1,9 m |
| Arcilla | 16 m² | 12 m² | 0,6 m |
| Roca | 4 m² | 0 | 0 |

Con la segunda más honda no pasa. Los 8 m² exactos no se han reproducido: las evidencias no dicen las profundidades de la partida.

**¿Lo exige la especificación?** El talud, sí (terraformación, regla 8). No volver a excavar lo que ya está más bajo, también (herramientas, regla 19), y el aviso sigue esa regla al pie de la letra. El corte dibujado, no: las historias 011 y 012 piden que en el cruce se vean las dos zanjas enteras. No se vio porque `DugFieldCrossingTests.Dig` (línea 329) excava sin taludes.

**Arreglo propuesto (sin probar)**, solo presentación, sin cambiar el hash:
- En `DugHistory`, la forma vale también en una celda de su banda que esté por debajo de su fondo por el talud de otra zanja que sigue en pie, si no se ha rellenado después y la obra ha llegado hasta allí (`HasComeUpTo`).
- Test antes: `DugFieldCrossingTests` con taludes reales de `TargetSurface`, en grava, limo y arcilla y en los dos órdenes.
- Archivos: `DugHistory`, quizá `DugField`, y los tests.
- [PREGUNTA: recomendado no avisar de las celdas que ya bajó otra excavación, porque ahí no falta nada por excavar. Toca el evaluador y va aparte]

## Pendiente, no solucionable aquí
- Capturas por el usuario; la 01-07 son anteriores a los arreglos. Falta ver en el juego la zanja seca junto a agua y volver a cavar un relleno.
- GPU de la lámina tras los arreglos y en la GPU mínima: medida en reposo.

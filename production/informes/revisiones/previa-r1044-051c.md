# Revisión previa: sesion/r1044-051c (historia herramientas 051c, el fantasma dibuja el arco que pondrá el clic)

> **Fecha**: 2026-12-27 · **Revisor**: sesión r1045-previa-r1044 (solo lectura, Opus) · **Diff**: `main...sesion/r1044-051c` (`21f3ac8b9` test → `844942a8a` test → `25b74f7d0` feat → `654411240` test → `21fc1e34f` docs)

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

**Repaso corto de la principal (2026-12-28), `e0c9597b0..289fd50cb`:** hallazgo 5 cerrado. Un extremo de lo añadido que queda a una diagonal de la rejilla del eje o menos ya no cuenta como cruce; test antes (`7e4f56b27`), con la guarda del cruce real a 3 mm. Leído el diff; el verde (116/116 de lo tocado) es el de la sesión.

Antes: tras el repaso de `d9b0bdc08..e0c9597b0`, los hallazgos 1 a 4 quedaron cerrados y se abrió el 5.

## Repaso de los arreglos (2026-12-27)
Leído el diff, sin compilar ni pasar tests (el verde es el de la ficha). Árbol limpio; el test (`d9b0bdc08`) va antes que el arreglo (`3e138ba33`).

| Hallazgo | Estado | Comprobado |
|---|---|---|
| 1. Fantasma sobre el último punto | Cerrado | `PlanGhost.cs:139-143`: misma condición que `RoadToolInput.cs:205`, también en recto. Con el gesto armado el fantasma sigue. |
| 2. Anuncio del imán en curva | Cerrado | `RoadMagnetCursor.cs:257-268`: solo anuncia si el fantasma acaba en el punto del imán. El cruce se busca sobre el eje de lo añadido, con tests en los dos sentidos. |
| 3. Final ajustado y ancla sin comparar | Cerrado | El final movido se compara con el plano del clic, con ancla y sin ella; el ancla conservada también. Los casos cercanos exigen que no haya fantasma. |
| 4. Muestreo repetido | Cerrado | `PlanGhost.cs:185` usa `SpanCrosses.AxisOf`; `ClickAddition` desaparece. |

**Lo que la sesión hizo de más: correcto.**
- **Al poner el punto de control**: `Add` lo arma sin ancla, así que anunciar una unión era falso. Tampoco sale «acércate para unir»: ese clic no se rechaza por lejanía (`RoadToolInput.cs:212`).
- **Sobre el último punto, en recto**: el clic confirma y no une nada.
- **Anillo visible**: marca a qué se ha pegado el imán, como ya decidía `RoadMagnet.Resolve`. Sin anuncio, `MagnetMarker` borra icono y texto.

**Hallazgo abierto**

5. **[MENOR, deuda anterior a la rama] En un tramo oblicuo, una unión en T se anuncia a veces como «cruce en X».**
   - **Dónde**: `MagnetAnnouncement.cs:277-290` (`SpanCrosses.Crosses`), con el pie que da `AxisQueries`, redondeado al milímetro.
   - **Escenario**: tramo de (50, 40) a (80, 50), último punto en (60, 60) y cursor en (55,274, 43,091). El pie redondeado es (55,674, 41,891), una fracción de milímetro al otro lado del eje. El tramo nuevo «cruza» el camino al que se une y sale «cruce en X».
   - **Frecuencia**: he repetido las cuentas de `Foot` y `Crosses` fuera del juego, en recto: 48 de 146 posiciones a lo largo de ese tramo. En curva la última cuerda pasa por la misma prueba.
   - **Al salir de una T** debería pasar lo mismo, porque el último punto es otro pie redondeado; esto no lo he calculado.
   - **Por qué no lo ven los tests**: los de unión en T usan tramos alineados con los ejes o pies que son vértices exactos.
   - **Por qué cuenta aquí**: la rama reescribe `SpanCrosses` y se arregla en un archivo que ya toca («Antes de integrar, todo lo solucionable»). El camino que se construye no cambia, solo el icono y el texto.
   - **Arreglo**: no contar como cruce el contacto a un milímetro o menos de los extremos de lo añadido, en el plano y en la red. Test antes: una T en un tramo oblicuo con el pie al otro lado, otra saliendo de ese pie, y un cruce de verdad que siga siendo X.

## Filtro sin modelo
- `comprobar-premisas.ps1`, `comprobar-historia.ps1 -Rama` y `comprobar-deuda.ps1 -Rama`: sin hallazgos. Árbol limpio y fusión con `main` sin conflictos.
- No he compilado ni pasado tests (otra sesión compila). El verde es el de la ficha; lo de abajo sale de leer el código.

## Hallazgos de la primera pasada (cerrados; ver el repaso)
1. **[MEDIO] Junto al último punto se ve un arco, pero el clic confirma el plano.**
   - **Dónde**: `src/Presentation/Tools/PlanGhost.cs:135-156` (`PlacesARoad` no mira `OnLastPoint`), frente a `RoadToolInput.cs:205`.
   - **Escenario**: curva tangente, trazo (20, 30) → (40, 30), cursor en (40,5, 31), a 1,1 m del último punto. El imán da `OnLastPoint` (menos de 2 m, `RoadMagnet.cs:106`), así que el clic pide confirmar y no pone nada. El fantasma abre el arco al radio mínimo de 3 m y dibuja uno de unos 5,4 m, hasta (42,4, 34,8).
   - **Por qué es de esta rama**: en recto lo tapaba la separación mínima; ahora se mide en el final ya abierto. Incumple el primer criterio y la regla 11. Se verá a menudo: tras cada clic el cursor suele quedar ahí.
   - **Arreglo**: sin fantasma con `OnLastPoint` y sin gesto armado, la condición del clic. Corrige además el caso recto anterior: entre 2 y 5 m, dentro de los 12 px del imán, el fantasma es una recta y el clic confirma.
2. **[MEDIO, deuda] El anuncio del imán sigue siendo el de la recta y promete uniones que el clic no hace.**
   - **Dónde**: `RoadMagnetCursor.cs:238-250` (`MarkOf`) y `MagnetAnnouncement.cs:77-85`.
   - **Fin movido por el radio**: último punto (40, 30) hacia el este e imán en un nodo construido en (41, 32,5). El arco se abre y acaba cerca de (42,1, 35,2), sin ancla (`CurveDrawing.EndAnchor`). `FittedPlan.Of` devuelve null porque el final no es el punto (`FittedPlan.cs:63`), se vuelve a la recta y salen anillo y «prolongar camino» o «unión a nodo». El clic no une nada.
   - **Sin solución o fuera del mapa**: no hay fantasma, pero el anillo y el anuncio de unión siguen, y el clic no pone nada.
   - **Cruce en X**: `SpanCrosses.AnyOf` mira la cuerda, no el arco: anuncia cruces que no hay y calla otros.
   - **Destino**: la ficha 048 (línea 57) lo dejaba para la 051c («el fantasma y el aviso del imán son los de la recta»), y esta ficha no lo recogió. Ninguna otra historia lo cierra.
   - **Arreglo**: con trazo en curso y curva, anunciar solo si el fantasma existe y acaba en el punto del imán; buscar el cruce sobre el eje del tramo nuevo. `MagnetAnnouncement.cs` sería el 6.º archivo de producción, dentro del tope de `CLAUDE.md`. Si la principal prefiere partirlo, historia de arreglo en esta misma rama.
3. **[MENOR, test] El final ajustado y el ancla no se comparan con el clic.**
   - **Dónde**: `tests/Presentation.Tests/Tools/PlanGhostCurveTests.cs:56-71`. El comentario dice que el fantasma acaba donde el clic, pero solo se comprueba si hay fantasma. Si este usara `click.Point` en vez del final abierto, ningún test fallaría.
   - Los dos casos ajustados (`:58-59`) están a menos de 2 m del último punto con `OnLastPoint` falso, algo que el imán real no da: son justo el hallazgo 1.
   - Todos los puntos son libres: nada prueba el ancla del fantasma, ni conservada ni perdida.
   - **Arreglo**: un ajustado alcanzable, como (41, 32,5), con `AssertSameAsThePlan`; otro con ancla; y los dos casos cercanos con `OnLastPoint`, sin fantasma.
4. **[MENOR, deuda] El eje del arco se muestrea con código repetido.** `PlanGhost.cs:215-222` rehace lo que ya hace `SpanCrosses.AxisOf(PlanStroke)` (`MagnetAnnouncement.cs:239`), interno del mismo ensamblado. **Arreglo**: llamarlo con el tramo añadido.

## Criterios (primera pasada; los fallos por los hallazgos 1 y 2 ya están arreglados)
| Criterio | Resultado |
|---|---|
| Tangente: mismo arco, o dos | Cumple lejos del último punto. Falla junto a él (hallazgo 1). |
| Tres puntos: recta sin control, arcos con gesto | Cumple. |
| Sin solución no hay fantasma | Cumple; el anuncio del imán no lo sigue (hallazgo 2). |
| Misma función; en recto no cambia nada | Cumple: `CurveDrawing.FitTo` para los dos; en recto añade el mismo tramo. `PlanGhostTests` sin tocar. |
| Rehacer con el cursor quieto | Cumple. `ArmedControl` entra en las entradas del cursor y del fantasma; el modo, en las del fantasma, y además sube `Version`. |
| Borde del mapa | Cumple. Mismo `RoadCurves` que el clic; `ValleyView.cs:221` lo asigna antes de `Mount`. |

## Memoria por fotograma
- **Cursor quieto**: `Frame` compara una estructura y vuelve antes de `Follow`. No reserva nada nuevo.
- **Cursor en movimiento, en curva**: una copia más del trazo (`CurrentPlanStroke` en `FitTo`) y los vértices del arco dos veces (borde del mapa y marca). Un arco de 500 m de radio son como mucho unos cientos de vértices, pocos KB: poco frente a ensamblar y cortar el plano entero, que ya se hacía. Sin hallazgo; no lo he medido.

## Cambio de test tras el corte (`844942a8a`)
No rebaja el criterio. Exigir flecha 0 en todo el plano era incorrecto: el ensamblador redondea la esquina. Ahora exige que la marca sea la recta exacta y que el plano sea idéntico al de poner ese punto, que es más estricto. Va antes que la implementación. Matiz: con la versión corregida ese caso ya pasaría sin implementar nada, así que de los «11 de 11» fallos iniciales, 10 valen como prueba; conviene decirlo en la ficha.

## Sin hallazgo
- **`RoadCurves` sin unificar en `RoadToolSetup`**: aceptable. Fantasma y clic leen el mismo objeto; moverlo solo cambia el estilo y toca dos archivos más.
- **Para la principal**: la épica (`herramientas-de-trazado.md:96`) sigue con la 051c en «Lista». La captura queda en la 048b.

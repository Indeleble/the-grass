# Revisión previa: sesion/r1062-088d4b (historia herramientas 088d4b, el muro levantado se dibuja)

> **Fecha**: 2026-12-28 · **Revisor**: sesión r1064-previa-r1062 (solo lectura, Opus) · **Diff**: `main...sesion/r1062-088d4b` (`d96a644d9` test → `56bbd6aad` feat → `748d1f017`, `9f3a15295` test → `1d8091968`, `ab0d3068c` docs)
> **Repaso**: 2026-12-28, sesión r1067-repaso-r1062 (solo lectura, Opus) · `685b82273` test → `03d63c90b` fix, `f5e37bc21` fix, `9579e61e1` docs

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

La estructura es buena: decide Presentation, el nodo solo pinta, y la malla se rehace cuando toca. Los dos hallazgos de la primera pasada están arreglados. Queda pendiente la captura, que solo puede ver el usuario.

## Filtro sin modelo
- `comprobar-historia.ps1`: sin problemas. `comprobar-deuda.ps1 -Rama`: sin avisos. `git diff --check`: limpio. Árbol de la rama limpio.
- Repaso: `comprobar-deuda.ps1 -Rama` y `git diff --check` repetidos, sin avisos; árbol limpio.
- Por encargo, en ninguna de las dos pasadas se ha compilado, ni pasado tests, ni abierto el juego. La batería es la que cita la ficha.

## Hallazgos (cerrados)
1. **[MEDIO, ARREGLADO en `03d63c90b`] Hundir el pie 0,25 m no siempre tapaba el hueco bajo el muro (CA-1 y CA-4).**
   - **Era**: el pie salía de la altura bilineal, y los triángulos del suelo pueden quedar por debajo hasta `|h00 + h11 − h10 − h01| / 4`: con 3 m de desnivel cruzado, 50 cm de hueco.
   - **Ahora**: el pie baja al centro de celda más bajo de los que rodean el punto y 0,25 m más (`BuiltWallSight.cs`, `WithItsFootInTheGround`).
   - **Comprobado por lectura**:
     - `WallProfile` corta en cada media celda, así que entre dos puntos seguidos el muro no sale de un cuadro. Los dos extremos quedan bajo el mínimo de ese cuadro, y también la recta que los une.
     - En la línea entre dos cuadros se miran los centros de ambos lados. Las posiciones sobre esa línea son exactas en `float`.
     - En el borde del mapa, `HeightAt` recorta a la celda del borde: no lee fuera.
     - La coronación no cambia. El trozo de más queda bajo tierra.
   - **Test**: el commit de test va antes, y la ficha anota el fallo con aserción (3 de 4 puntos sobre 0 m). Es el caso pedido, tres centros bajos y uno alto. El test de la ladera cubre los puntos sobre la línea de centros.
   - **Coste**: de 4 a 9 lecturas de altura más por punto, solo al rehacer.
2. **[MENOR, ARREGLADO en `f5e37bc21`] El tono de la línea estaba en el código.** `BuiltWallsNode` usa ya `look.BorderShade` multiplicando el color, como `PlanMaterials.BorderOf`. No queda la constante.

## Observaciones del repaso (no cuentan como defecto)
- La cuenta del tono (tres productos) está ya en tres sitios: `PlanMaterials.BorderOf`, `RoadEditMarksDrawing.Darkened` y `BuiltWallsNode`. El valor es uno solo, el de `data/`. Si se toca otra vez, conviene una función común.
- `WallProfile` omite el tramo cuyos dos extremos tienen el suelo bilineal a la altura de la coronación o más. Con mucho desnivel cruzado, el suelo dibujado puede quedar algo por debajo y faltar ahí un trozo de muro. Es anterior a esta rama y pasa igual en el alzado previo (CA-1 pide que sean iguales). No visto en el juego: mirarlo donde el muro se mete en la ladera.

## Cuándo se rehace la malla y su coste
- **Fotograma sin cambios**: una comparación de referencia y una marca. No reserva memoria ni toca la malla.
- **Por chunk recibido**: solo los de relieve consultan un `HashSet`. Los de otras capas salen antes.
- **Se rehace** si cambia `BuiltWalls.Runs` o llega relieve de un chunk bajo un muro o de sus ocho vecinos, como mucho una vez por fotograma. Un acopio nuevo no la rehace.
- **Al rehacer** se miden y suben todos los muros, no solo el afectado. Mientras una obra excava junto a un muro puede pasar en cada fotograma. El coste crece con el largo total y **no está medido**. Con una o dos presas no se espera problema; conviene mirar el tiempo de fotograma en el paso 5 de la ficha. No se cuenta como defecto.
- **Orden**: `ShowTheBuiltWalls` va después de `_feed.Frame`, así que muros y suelo son de la misma publicación. `_ExitTree` suelta la suscripción.

## Carga de una partida con muros
- El juego aún no tiene cargar (`SessionHost` solo crea), así que no se puede probar. Por lectura, funcionará:
  - `EarthworksPublisher` comparte los muros en cada publicación, también en la primera;
  - se espera a `_feed.Built`, y entonces `Runs` es distinto de lo dibujado: salen todos a la vez;
  - una sección guardada sin `Line` se dibuja a lo ancho de su celda (088d4).
- Si la carga reutilizara el mismo `ValleyView`, los chunks de la copia completa levantarían la marca. No hace falta código nuevo.

## Decisiones aplicadas por la sesión
| Decisión | Opinión |
|---|---|
| Gris `unknown_colour` opaco, plano y sin sombreado | Aceptable para el MVP. Ata el muro al color «sin clase» del plano; si el usuario quiere otro, pide un dato propio. Lo confirma en la captura. |
| Línea con `border_shade` | Correcta: igual que el alzado previo. |
| Pie en el centro más bajo y 0,25 m más | Correcta cerca. Con la malla gruesa de lejos no está garantizado; se mira en la captura. |
| «Contiguo» son los ocho chunks vecinos | Correcta. La altura solo lee una celda más allá, así que sobra margen. |

Para la captura: el muro es una lámina sin grosor, como el alzado previo. En vista cenital solo se verá la línea de la coronación.

## Criterios contra tests
- **CA-1**: mismo `WallProfile.Sample` y mismo `WallGround` que el alzado, con test. «Sin huecos» se cumple ya en la malla cercana.
- **CA-2**: cumple, con test. En el juego no se puede probar.
- **CA-3**: cumple. Hay tests de chunk propio, vecinos, lejano, otra capa, borde del mapa y muro que cambia de sitio.
- **CA-4 y captura**: pendientes del juego. El pie tiene ya un test con desnivel cruzado.

## Destino de «demoler un muro»
- **Quién lo recoge hoy**: herramientas 005, criterio CA-92 (demoler desde la ficha del muro). Está Bloqueada y arrastra subir, bajar, recortar y ampliar, que dependen de la épica aplazada `muros-editables`.
- **Qué hay hecho**: la orden (terraformación 012b), los muros publicados (088d4) y su dibujo (esta).
- **Qué falta**: la ficha en pantalla (020, Lista), seleccionar un muro con el clic (**sin historia**) y que la publicación dé el `WallId` que pide la orden: `StandingWall` solo lleva el encargo (`WallSupport.cs:13`).
- **¿Es del MVP?** Según lo escrito, no: `production/estado.md` deja «cancelar y demoler desde la interfaz» para después del primer hito, y la meta del MVP no lo nombra.
- **Recomendación**: preguntárselo al usuario y proponer que entre, como entró borrar caminos el 2026-12-26. Una presa mal puesta es hoy permanente: Ctrl+Mayús+Z solo cancela encargos sin terminar, y trazar otra encima se rechaza (`cell_already_walled`).
- **Forma**: sacar de la 005 una historia propia, «Demoler un muro entero desde su ficha», con la selección del muro, dependiente de 020 y 088d4b. Debe recoger la comprobación en el juego de CA-2. Pedirlo desde la herramienta de terreno, sin ficha, cambiaría la regla 23 aprobada.

## Para la principal
- Tabla de la épica: la 088d4b sigue como Bloqueada. En la ficha 005, «los muros publicados a la vista: sin historia» está desfasado en parte (088d4 da línea y cotas, no material).
- La rama se puede integrar. La historia sigue `Implementada` hasta que el usuario acepte la captura.

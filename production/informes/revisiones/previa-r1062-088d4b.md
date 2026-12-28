# Revisión previa: sesion/r1062-088d4b (historia herramientas 088d4b, el muro levantado se dibuja)

> **Fecha**: 2026-12-28 · **Revisor**: sesión r1064-previa-r1062 (solo lectura, Opus) · **Diff**: `main...sesion/r1062-088d4b` (`d96a644d9` test → `56bbd6aad` feat → `748d1f017`, `9f3a15295` test → `1d8091968`, `ab0d3068c` docs)

Veredicto: CON DEFECTOS
Hallazgos abiertos: 2
Deuda solucionable pendiente: 2

La estructura es buena: decide Presentation, el nodo solo pinta, y la malla se rehace cuando toca. Los dos hallazgos son también la deuda contada, y se arreglan sin archivos nuevos.

## Filtro sin modelo
- `comprobar-historia.ps1`: sin problemas. `comprobar-deuda.ps1 -Rama`: sin avisos. `git diff --check`: limpio. Árbol de la rama limpio.
- Por encargo, no se ha compilado, ni pasado tests, ni abierto el juego. La batería es la que cita la ficha.

## Hallazgos
1. **[MEDIO] Hundir el pie 0,25 m no siempre tapa el hueco bajo el muro (CA-1 y CA-4).**
   - **Dónde**: `src/Presentation/Tools/BuiltWallSight.cs:19` (`FootSinkM`) y `:62`.
   - **Por qué**: el pie sale de la altura bilineal (`TerrainHeightSampler.HeightAt`), pero el terreno se dibuja con triángulos de 2 m entre centros de celda (`terrain_surface.gdshader`, `vertex()`, diagonal alterna). Entre cuatro centros, el triángulo puede quedar por debajo de la bilineal hasta `|h00 + h11 − h10 − h01| / 4`. Con más de 1 m de desnivel cruzado, eso supera 0,25 m.
   - **Escenario**: un muro en oblicuo pasa entre cuatro celdas. Tres están excavadas hasta la base (lo admite D94) y la cuarta sigue `D` por encima. Con la diagonal desfavorable queda este hueco:

     | `D` | Hueco máximo | Cruces del cuadro con más de 2 cm |
     |---|---|---|
     | 1 m | 0 | 0 % |
     | 1,25 m | 6 cm | 23 % |
     | 1,5 m | 12,5 cm | 32 % |
     | 2 m | 25 cm | 41 % |
     | 3 m | 50 cm | 49 % |

     Cálculo numérico del revisor (20.000 líneas al azar por fila, solo con la diagonal desfavorable); no visto en el juego. Los taludes de 35° y 40° de `data/world/substrates` dan 1,4 y 1,7 m por celda, y la roca (90°) más.
   - **Arreglo**: bajar el pie de cada punto al mínimo de los centros de celda que lo rodean (en la línea entre dos cuadros, los de ambos lados) y conservar los 0,25 m para el terreno lejano, de malla más gruesa. Ningún triángulo baja de ese mínimo. `WallGround.CellHeightAt` ya da esas alturas: solo cambian `BuiltWallSight.cs` y su test.
   - **Test antes**: tres centros a 0 m y uno a 2 m, con un muro que cruza el cuadro. El pie no pasa de 0 m en ningún punto.
2. **[MENOR] El tono de la línea está en el código y ya existe en `data/`.**
   - **Dónde**: `src/Game/Tools/BuiltWallsNode.cs:16` (`EdgeShade = 0.5f`).
   - **Por qué**: es aspecto, no un valor técnico, y `plan_view.border_shade` (0,45) ya dice lo mismo para el alzado previo (`PlanMaterials.BorderOf`). Si se cambia el dato, el muro construido no lo sigue, y la decisión del usuario es que se dibuje igual que el alzado.
   - **Arreglo**: usar `look.BorderShade` multiplicando el color, como `BorderOf`. `Darkened(x)` no sirve igual: multiplica por `1 − x`.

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
| Línea al 50 % | No: hallazgo 2. |
| Pie hundido 0,25 m | Hundirlo es correcto; la cantidad no basta: hallazgo 1. |
| «Contiguo» son los ocho chunks vecinos | Correcta. La altura solo lee una celda más allá, así que sobra margen. |

Para la captura: el muro es una lámina sin grosor, como el alzado previo. En vista cenital solo se verá la línea de la coronación.

## Criterios contra tests
- **CA-1**: mismo `WallProfile.Sample` y mismo `WallGround` que el alzado, con test. «Sin huecos» no se cumple siempre (hallazgo 1).
- **CA-2**: cumple, con test. En el juego no se puede probar.
- **CA-3**: cumple. Hay tests de chunk propio, vecinos, lejano, otra capa, borde del mapa y muro que cambia de sitio.
- **CA-4 y captura**: pendientes del juego. El test del pie usa suelo llano, que no puede mostrar el hallazgo 1.

## Destino de «demoler un muro»
- **Quién lo recoge hoy**: herramientas 005, criterio CA-92 (demoler desde la ficha del muro). Está Bloqueada y arrastra subir, bajar, recortar y ampliar, que dependen de la épica aplazada `muros-editables`.
- **Qué hay hecho**: la orden (terraformación 012b), los muros publicados (088d4) y su dibujo (esta).
- **Qué falta**: la ficha en pantalla (020, Lista), seleccionar un muro con el clic (**sin historia**) y que la publicación dé el `WallId` que pide la orden: `StandingWall` solo lleva el encargo (`WallSupport.cs:13`).
- **¿Es del MVP?** Según lo escrito, no: `production/estado.md` deja «cancelar y demoler desde la interfaz» para después del primer hito, y la meta del MVP no lo nombra.
- **Recomendación**: preguntárselo al usuario y proponer que entre, como entró borrar caminos el 2026-12-26. Una presa mal puesta es hoy permanente: Ctrl+Mayús+Z solo cancela encargos sin terminar, y trazar otra encima se rechaza (`cell_already_walled`).
- **Forma**: sacar de la 005 una historia propia, «Demoler un muro entero desde su ficha», con la selección del muro, dependiente de 020 y 088d4b. Debe recoger la comprobación en el juego de CA-2. Pedirlo desde la herramienta de terreno, sin ficha, cambiaría la regla 23 aprobada.

## Para la principal
- Tabla de la épica: la 088d4b sigue como Bloqueada. En la ficha 005, «los muros publicados a la vista: sin historia» está desfasado en parte (088d4 da línea y cotas, no material).
- El hallazgo 1 cambia lógica con test y pide repaso. El 2 cabe en la vía corta.

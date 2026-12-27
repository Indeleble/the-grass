# Revisión previa a integrar: r1029-veg032b (vegetación 032b, la orilla reverdece en pantalla)

> **Fecha**: 2026-12-27 · **Revisor**: sesión r1031-previa-r1029 (solo lectura, Opus) · **Diff**: `main...sesion/r1029-veg032b` hasta `e0c3be6c1`

Veredicto: CON DEFECTOS
Hallazgos abiertos: 6
Deuda solucionable pendiente: 0

El cableado y la conversión están bien. El defecto serio está en cómo se mezclan la hierba verde y la seca: con los datos reales, la paja no se vería en todo el verano. Las capturas no lo muestran porque la hierba de prueba usa los casos extremos. No he compilado ni ejecutado nada, por encargo: los hallazgos salen de leer el código, los datos y las capturas.

## Hallazgos
1. **[SERIO] Una celda que se agosta se ve desnuda, no pajiza.** `terrain_surface.gdshader`, `grass_cell`: `dry = cover.r > 0.0 ? 0.0 : …`.
   - Basta un resto de verde para ocultar toda la paja de la celda. El verde baja poco a poco: `herb_withering_per_day` 0,03 y 6,0875 días naturales por día de juego dan un 17 % al día. `HerbaceousPublisher` publica 15 escalones y solo da 0 por debajo de h ≈ 0,033.
   - Escenario (limo, h = 1, se retira el agua): hacen falta unos 19 días de juego de agostamiento, más unos 4 de retraso (ficha 038), y el verano dura 15. Al final del verano h ≈ 0,13 y la seca ≈ 0,87, pero se pinta un verde de fuerza ≈ 0,46 sobre suelo desnudo, sin paja. Ya en otoño, la paja aparece de golpe.
   - Incumple el criterio 3, la tabla de «Requisitos visuales» («Herbácea agostada: pajizo, textura de paja») y CA-41. También estropearía la escena de la 039 («donde el agua se retira se agosta»).
   - Arreglo: que el verde mande por cobertura, no por celda, por ejemplo `dry = grass_strength[seca] * (1.0 - green)`. Con verde pleno no asoma paja y al agostarse aparece poco a poco. Reescribir la decisión propia de la ficha y añadir capturas con mezclas reales: verde/seca de 0,5/0,5, 0,13/0,87 y 0,07/0,93.
2. **[MEDIO] El camino real de la hierba no se ha ejecutado.** Ficha, «Medidas»: `UploadGreenery` y `CommitGreenery` solo se han ejecutado al construir, y la subida se midió con una imitación en GDScript. La historia tenía el encargo de ejecutar las texturas de la 032 y medir la subida.
   - Un fallo en la cadena publicación → réplica → `GreeneryFeed` → textura no lo habría visto nadie en el motor. El publicador ya está montado (`SessionVegetation.cs:52`) y la humedad sale de la cercanía al agua, así que la orilla del río debería reverdecer en unos días de juego.
   - Arreglo: con el mismo guion, dejar correr la partida unos días junto al río, capturar la orilla y medir el fotograma en que sube la cuota. Si no se puede, decir por qué.
3. **[MEDIO] El coste en GPU no dice cuánta hierba había en pantalla.** En las capturas la hierba ocupa una parte mínima. Los píxeles sin hierba salen de `paint_grass` antes de calcular el ruido (cinco `road_noise`), así que, si se midió esa escena, los +0,13 a +0,43 ms son casi solo las lecturas de textura.
   - La 039 mide el cierre del día en CPU, no la GPU con el valle verde: nadie recoge el caso caro. La GPU mínima de ADR-0017 rinde ≈ 0,45 veces la del portátil.
   - Arreglo: medir a 150 m, 400 m y 3 km con todas las capas llenas y anotar la escena. Corregir además el recuento de la autorrevisión: entre 1 y 2 celdas por píxel son 45 lecturas, no 36 (cuatro tomas más la central).
4. **[MENOR] Una captura «sin hierba» tiene hierba.** `grava-150m-sin-hierba.png` muestra a la derecha los dos parches de prueba de la arena. Arreglo: repetirla con las capas a cero.
5. **[MENOR] El parpadeo en movimiento no tiene destino.** Está en «Sin verificar», y de él depende un hallazgo del especialista que se dejó sin cambios (el ruido se desvanece tarde). La 039 no lo pide. Arreglo: sacar una serie de fotogramas con la cámara en movimiento; si no se puede, dejar escrito un texto de criterio para la 039, que añadirá la principal.
6. **[MENOR] Números sin nombre en el sombreador.** En `paint_grass`, el `smoothstep(0.4, 0.6, strand)` fija cuánta paja se ve, y es el único ajuste del dibujo que no es una constante con nombre como las demás `GRASS_*`.

## Criterios frente a las capturas
| Criterio | Resultado |
|---|---|
| 1. Verde sobre el sustrato, según h | Se ve en limo, arena y grava; la rala, más tenue. Las vistas sin hierba de limo y arena están limpias |
| 2. Extremos de la curva y h = 0 | Cumplido, con test |
| 3. Verde, agostada y desnudo se distinguen | Con datos extremos, sí; con los de la partida, **no** (hallazgo 1) |
| 4. Arena y grava | El verde se reconoce en la arena a 150 m. En la grava se ve tenue, y la ficha lo anota |
| 5. Franja sin dientes de sierra | La franja pintada sale continua a 150 m. Falta la orilla real (hallazgo 2; la zanja, en la 039) |
| 6. En gris | Se distinguen por la textura; la rala sobre grava es lo más débil |
| 7. Colores y curva de `data/` | Cumplido por código: conversión con test y enlace |
| 8. Rendimiento | Medida parcial (hallazgos 2 y 3) |

## Comprobado y sin defecto
- **Posición y filtrado:** `UV` está en celdas y el medio desplazamiento se aplica al vértice, así que `floor(uv + 0.5)` da la celda correcta. Los pesos de la B-spline suman 1 y las lecturas entre regiones pasan por la capa vecina. `filter_nearest` es correcto porque solo se usa `texelFetch`.
- **Mezcla:** hierba sobre el color de sustrato y camino por encima, en ese orden. El ruido del camino no cambia. Las derivadas se toman antes de cualquier salida.
- **`Terrain3DView`:** el aspecto se da antes de `Build`, y cada reconstrucción enlaza el material nuevo antes de soltar las texturas viejas. Sin hierba, `grass_regions` queda a cero y no se pinta.
- **`ValleyView`:** da las dos cosas que pedía la 032c (`TerrainBuildSource.Greenery` y `ValleyConsumers.Greenery`), con la cuota propia de la hierba. `ValleyTerrainFeed` suscribe la cola y la vacía tras construir.
- **Liberación:** al reconstruir se liberan texturas e imágenes. Al salir no hay `Dispose` explícito, igual que con las de caminos desde antes; no es una fuga durante la partida.
- **Dependencia `Terrain` → `Valley`:** la crea el tipo `TerrainGreeneryLook`, cuyo archivo fija la ficha. No se cuenta como hallazgo.

## Las decisiones propias frente a la especificación
- «Manda el verde» por celda: choca con la especificación (hallazgo 1).
- B-spline de 3 × 3, tamaños y contrastes como constantes del dibujo, y sombra bajo la paja: compatibles. Quedan para el visto bueno del usuario.

## Filtro y proceso
`comprobar-premisas.ps1` y `comprobar-historia.ps1 -Rama`: sin hallazgos. `comprobar-deuda.ps1 -Rama`: ninguna deuda tocada. `git diff --check` y árbol de la rama: limpios. El test (`8a87b2544`) va antes que la implementación. 5 archivos de producción.

**Apuntado, no es deuda de la rama:** el faldón copia el sustrato y no la hierba, así que la franja verde del río se cortará en el borde del mapa. La render 041 ya deja fuera plantas y caminos; conviene mirarlo en la captura de la 039.

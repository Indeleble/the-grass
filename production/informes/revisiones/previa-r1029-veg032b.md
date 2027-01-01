# Revisión previa a integrar: r1029-veg032b (vegetación 032b, la orilla reverdece en pantalla)

> **Fecha**: 2026-12-27 · **Revisor**: sesión r1031-previa-r1029 (hasta `e0c3be6c1`); **repaso**: sesión r1033-repaso-r1029 (`e8fe11aa2..8331f4f8d`, solo lectura, Opus)

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

**Principal** (2026-12-27): añadidos a la 039 el criterio del borde del mapa y el de la cámara en movimiento, como pide el repaso.

El código está listo. La deuda pendiente es una línea que falta en la ficha 039: el corte de la hierba en el faldón no tiene destino (texto propuesto abajo). Cuando la principal la añada, este contador pasa a 0 sin otro repaso.

## Repaso de los arreglos
Hecho leyendo el diff, la ficha y las 25 capturas. No he compilado, ejecutado el juego ni repetido las medidas: las cifras son las de la ficha.

| Hallazgo | Estado | Comprobación |
|---|---|---|
| 1 (serio) | **Cerrado** | La paja ya no se anula por celda. La fórmula de la sesión es correcta y mejor que la que propuse: `paint_grass` pinta el verde encima de la paja con `mix(…, green, green_cover)`, que ya la atenúa por (1 − verde); mi factor la habría atenuado dos veces. Con verde pleno no asoma. Con 0,13/0,87 queda verde ≈ 0,46 sobre paja ≈ 0,94. La sombra suma como mucho 0,70, así que el color no sale negativo. En `limo-150m`, `limo-35m-mezclas`, `arena-150m` y `grava-150m` el paso de verde a pajizo es gradual. Decisión propia reescrita en la ficha |
| 2 (medio) | **Cerrado** | Partida real a 50x hasta el día 4: `real-orilla-*` muestra la orilla verde por la cadena completa, y la vista sin hierba, limpia. Subida real: 0,44 ms de mediana y 0,79 de máximo, dentro de los 2 ms |
| 3 (medio) | **Cerrado** | Medido con las capas llenas a 0,5/0,5, escena en `llenas-*`: +0,17, +0,22 y +0,51 ms a 150 m, 400 m y 3 km. Recuento corregido a 45 lecturas |
| 4 (menor) | **Cerrado** | `grava-150m-sin-hierba` no tiene parches |
| 5 (menor) | **Cerrado** | Series `movimiento-*` y cambio medido entre fotogramas (media 0,18 de 255 a 150 m y 0,06 a 400 m). En las series no se aprecia parpadeo |
| 6 (menor) | **Cerrado** | `GRASS_STRAW_EDGE`, con los mismos valores |

**Criterios que cambian:** el 3 se cumple con mezclas reales (falta una agostada salida de la partida: es de la 039). El 5 se cumple en el río: a 150 m solo quedan escalones leves y difuminados, que siguen a los del agua. El 8 está medido.

## Pendiente: el corte de la hierba en el faldón no tiene destino
La ficha dice «mirar en la 039», pero **la 039 no lo nombra** en ningún criterio, y tampoco lo recoge otra historia, `deuda-tecnica.md` ni `hallazgos-abiertos.md`. La render 041 lo deja fuera de alcance. En `llenas-3000m` (todo el valle verde, caso extremo) se ve un corte recto en el borde; en la partida solo afectaría a la franja del río y a lo que se riegue junto al borde.
- No es un defecto de esta rama: ADR-0017 D6 pide el faldón «sin plantas», y si eso incluye la hierba pintada lo decide el usuario.
- Criterio propuesto para la 039: «Captura del borde del mapa por donde entra y sale el río, a 150 m y a la distancia máxima, con la orilla verde: el usuario decide si acepta que la hierba acabe en el borde (ADR-0017 D6). Si no, se escribe una historia de render para que el faldón copie también el verde».

**Con destino, no cuenta como deuda:** la render 020b exige terreno y faldón ≤ 2 ms de GPU a la distancia máxima. Aquí el total medido a 3 km pasa de 1,91 a 2,42 ms con todo verde. La ficha no dice si es el fotograma entero, así que no prueba un incumplimiento; conviene que la 020b mida con las capas llenas.

# Revisión inicial (hasta `e0c3be6c1`)
Se conserva como estaba: 1 serio, 2 medios y 3 menores, todos cerrados arriba.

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

# Revisión previa: sesion/r1101-zanjas-en-el-valle (suavizado 007 y 007b, las zanjas rectas en el valle)

> **Fecha**: 2026-12-29 · **Revisor**: sesión r1102-revision-valle (solo lectura, Opus) · **Diff**: `main...sesion/r1101-zanjas-en-el-valle` (`c86f41d4a`..`31044883a`) · **Repaso**: 2026-12-29, `31044883a`..`97e991e7b`

Veredicto: CON DEFECTOS
Hallazgos abiertos: 1
Deuda solucionable pendiente: 1

Tras el repaso: 2, 3 y 4 cerrados. El 1 está arreglado a lo largo de la zanja, pero no en sus extremos: eso es el hallazgo 5 (medio), que es también la deuda solucionable.

## Filtro sin modelo
- Primera pasada: `comprobar-premisas`, `comprobar-deuda -Rama`, `comprobar-historia -Rama`, `validar-docs` y `git diff --check`, sin hallazgos. Repaso: solo los dos últimos, limpios.
- La batería no se ha repetido: la ficha cita la pasada tras los arreglos.
- **Prueba propia**, en las dos pasadas: un programa desechable en Release con las clases reales de la rama y los taludes reales (`TargetSurface`). El recorte del agua se ha copiado del sombreador a C#; no se ha jugado.

## Hallazgo abierto
5. **[MEDIO] En roca honda, junto a las esquinas del extremo queda talud seco.** `src/Game/Water/water_surface.gdshader:78-100` (`dug_uphill`, `dug_foot_level`).
   - **Causa**: el pie se busca en un solo paso recto, con la pendiente del campo en el píxel. Cerca del extremo plano, `DugShape.SignedDistanceMm` toma el máximo de dos distancias y el campo hace un quiebro: el paso se queda corto, fuera del borde, y los tres intentos salen secos. La diferencia hacia delante de `dug_uphill` lo empeora.
   - **Escenario**: extremo de una zanja en roca con agua hasta el 90 %. Superficie seca por extremo (2, 4 y 6 m de ancho, 5 posiciones de cada uno):

   | Hondo | 0° | 17° | 30° | 45° |
   |---|---|---|---|---|
   | 3 m | 0-1,3 m² | 0-0,2 m² | 0-0,1 m² | 0-0,3 m² |
   | 5 m | 1,6-5,1 m² | 0-2,0 m² | 0-1,9 m² | 0-2,3 m² |

   - Faltan hasta 3,1 m de agua. Con 2 m de hondo no pasa de 0,1 m². En grava, limo y arcilla no hay huecos (270 casos). Las capturas 11-13 no lo muestran.
   - **Arreglo propuesto, probado en la copia en C#, no en el juego**: diferencias centrales en `dug_uphill` y bajar al borde en dos pasos, leyendo otra vez el campo en cada uno, antes de los tres intentos hacia dentro. Las diferencias centrales solas no bastan. Con los dos pasos no queda superficie seca en ningún caso de la tabla, y una zanja seca al lado sigue seca. Captura: extremo a 0°, en roca, 5 m de hondo.

## Hallazgos cerrados
1. **[MEDIO] En roca, el agua no llegaba al borde dibujado.** `9eb29a889`: fuera de los extremos ya no queda franja seca (2, 4 y 6 m de ancho, 5 ángulos, 1, 2 y 5 m de hondo), los vértices de todo píxel que debe llevar agua la encuentran y una zanja seca a 2-8 m no se dibuja mojada.
2. **[MEDIO] Sin zanjas, cada cambio de hierba costaba 40-43 ms y 610 KB.** `151ead142`, con su test antes (`25d76b80f`): 0,01 ms y 0 KB con el mapa real. Con 152 km de zanjas, 1-2 ms y 204 KB en el fotograma del cambio. Quitar de `_values` los trozos vacíos es correcto: los que siguen excavados están en `_listedByChunk`.
3. **[MENOR] Nadie comprobaba que la hierba se volviera a subir.** El test del cableado pasa ahora `Greenery` y mira los trozos subidos.
4. **[MENOR] La ficha 007 atribuía el corte del cruce a la simulación.** Corregido, con enlace a la historia 013.

## Lo comprobado sin hallazgo
- **Hilos**: `ValleyDug` solo se usa en el hilo principal. De la publicación guarda matrices inmutables, nunca un búfer, y se puede usar después de `Release`.
- **Orden y réplica**: la réplica se aplica antes de `Take` y no se modifica: cámara, herramientas y muros siguen leyendo el suelo real. Las teselas van antes que las subidas de suelo y hierba.
- **Reservas por fotograma**: 0 B sin cambios, medido.
- **Carga de partida**: el primer dibujo usa el suelo real y los fotogramas siguientes ponen las teselas. No queda ningún trozo relleno sin su tesela; si no cabe, se ve el suelo real.
- **Lámina**: `ShareDug` copia los 7 uniformes una vez. Es válido, porque las texturas se actualizan sin cambiar de objeto y el terreno se construye una vez por partida.
- **Partidas sin zanjas, dibujo**: el sombreador del agua sale en la primera lectura de la indirección y el resto no cambia. `dug_layer_at` solo separa esa lectura; el campo del terreno da lo mismo.
- **Otros arreglos tras el especialista**: la zanja seca junto a agua, la mezcla en el borde y el error de `ShareDug` son correctos por lectura.

## Los tres reclamos que faltaron
`GreeneryFeedTests`, `ValleyRoadFieldTests` y `ValleyTerrainFeedTests` se tocaron sin reclamar en la primera pasada. Solo implementan `ITerrainDraw.Redraw` en sus dobles y no cambian ninguna aserción. No es un defecto del código; la principal debe añadirlos al reclamo.

## Para una historia (ya es la 013): el corte junto al cruce, que no cuenta como hallazgo
**La simulación no deja un tapón.** Tras las dos zanjas, ninguna celda de la banda de la segunda queda por encima de su fondo. La causa es doble:
1. **El aviso.** `Dig` (`TerraformingPlanEvaluator.cs:347-350`) cuenta como «sin excavar» toda celda que ya está a la cota del fondo o por debajo: las del cruce y las del **talud** de la primera, que ya había bajado más que el segundo fondo. Sigue al pie de la letra la regla 19 de herramientas.
2. **El corte que se ve.** `DugHistory.HoldsBelow` (`DugHistory.cs:76-91`) solo admite una celda más honda si está en la **banda** de otra zanja y a su cota. La del talud no lo está, `DugField.Covers` la da por talud de la primera y se dibuja rellena: se ve tierra donde la simulación tiene un hueco. Los tests no lo ven porque `DugFieldCrossingTests.Dig` excava sin taludes.

**Medido** (bandas de 2 m, primera de 2 m de honda, segunda de 1 m; con la segunda más honda no pasa):

| Suelo | Aviso | De ello, talud | Eje dibujado cerrado |
|---|---|---|---|
| Grava y limo | 20 m² | 16 m² | 1,9 m |
| Arcilla | 16 m² | 12 m² | 0,6 m |
| Roca | 4 m² | 0 | 0 |

El arreglo propuesto, sus tests y la pregunta sobre el aviso están en la ficha de la 013.

## Pendiente, no solucionable aquí
- Capturas por el usuario; las 01-07 son anteriores a los arreglos y las 11-13, de una escena de prueba. Falta ver en el juego la zanja seca junto a agua y volver a cavar un relleno.
- GPU de la lámina tras los arreglos y en la GPU mínima: medida en reposo.

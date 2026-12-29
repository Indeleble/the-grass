# Revisión previa: sesion/r1101-zanjas-en-el-valle (suavizado 007 y 007b, las zanjas rectas en el valle)

> **Fecha**: 2026-12-29 · **Revisor**: sesión r1102-revision-valle (solo lectura, Opus) · **Diff**: `main...sesion/r1101-zanjas-en-el-valle` (`c86f41d4a`..`31044883a`) · **Repasos**: 2026-12-29, `31044883a`..`97e991e7b` y `97e991e7b`..`072393b02`

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

**Repaso corto de la principal** (vía corta, solo texto): hallazgo 6 cerrado citando el resto en la fila S8 de la épica; el enlace desde la ficha se añade al integrar.

Tras el segundo repaso: el 5 y los tres del especialista están arreglados y **el código no tiene defectos abiertos**. Queda el 6 (menor), solo de texto: dar destino al resto que la ficha 007b deja en «Pendientes». Es también la deuda. Cabe en la vía corta: lo puede cerrar la principal sin otra sesión.

## Filtro sin modelo
- Primera pasada: `comprobar-premisas`, `comprobar-deuda -Rama`, `comprobar-historia -Rama`, `validar-docs` y `git diff --check`, sin hallazgos. Primer repaso: solo los dos últimos, limpios. Segundo: solo `git diff --check`, limpio.
- La batería no se ha repetido: la ficha cita la pasada tras los arreglos.
- **Prueba propia**, en las tres pasadas: un programa desechable en Release con las clases reales de la rama y los taludes reales (`TargetSurface`). El recorte del agua se ha copiado del sombreador a C#; no se ha jugado.

## Hallazgo abierto
6. **[MENOR] El hueco entre dos zanjas pegadas en roca no tiene destino.** `historia-007b-la-lamina-sigue-la-forma.md`, «Pendientes»: con 2 m de diferencia de nivel faltan hasta 3 m² de agua en la esquina del extremo, y quitarlo «exige más vértices junto a las zanjas», pero no dice quién lo recoge. Ninguna historia ni deuda lo cita.
   - **Es aceptable no arreglarlo aquí**: la lámina tiene un vértice cada 4 m; antes faltaban hasta 16 m² y la alternativa probada levanta picos.
   - **Arreglo**: citarlo en la fila S8 («Más vértices cerca de la cámara») de `production/epics/suavizado-del-terreno.md`, que hoy no habla del agua, y enlazar la fila desde la ficha.

## Hallazgos cerrados
1. **[MEDIO] En roca, el agua no llegaba al borde dibujado.** `9eb29a889`: fuera de los extremos ya no queda franja seca (2, 4 y 6 m de ancho, 5 ángulos, 1, 2 y 5 m de hondo), los vértices de todo píxel que debe llevar agua la encuentran y una zanja seca a 2-8 m no se dibuja mojada.
2. **[MEDIO] Sin zanjas, cada cambio de hierba costaba 40-43 ms y 610 KB.** `151ead142`, con su test antes (`25d76b80f`): 0,01 ms y 0 KB con el mapa real. Con 152 km de zanjas, 1-2 ms y 204 KB en el fotograma del cambio. Quitar de `_values` los trozos vacíos es correcto: los que siguen excavados están en `_listedByChunk`.
3. **[MENOR] Nadie comprobaba que la hierba se volviera a subir.** El test del cableado pasa ahora `Greenery` y mira los trozos subidos.
4. **[MENOR] La ficha 007 atribuía el corte del cruce a la simulación.** Corregido, con enlace a la historia 013.

5. **[MEDIO] En roca honda, talud seco junto a las esquinas del extremo.** `ff5e36cce`: diferencias centrales y bajada al borde en dos pasos. Ver «Segundo repaso».

**Los tres del especialista de sombreadores**, en `ff5e36cce`:
- **[MEDIO] Zanja seca pintada con el agua de la de al lado**: cerrado. La búsqueda no sale de la zanja en la que entra y una celda seca en el fondo manda sobre el agua vecina.
- **[MEDIO] Coste de los vértices secos**: cerrado con medida de la sesión: la lámina cuesta 0,24 ms como mucho, con tope de 1,2 ms.
- **[MENOR] Dos aguas a distinta altura**: de 44 a 6,5 m² de hueco en 6 casos. El resto es el hallazgo 6.

## Segundo repaso: medida propia
Sombreador nuevo copiado a C#, con vértices y lámina, en roca, arcilla, grava y limo; bandas de 2, 4 y 6 m, 4 ángulos, 2, 3 y 5 m de hondo, agua al 30, 60 y 90 %. La sesión solo midió roca. Superficie por caso, el peor:

| Situación | Casos | Falta agua | Sobra agua |
|---|---|---|---|
| Una zanja llena | 1 728 | 0,20 m² (roca, 5 m) | 0 |
| Agua hasta la mitad de la zanja (sin mirar los 4 m a cada lado del frente) | 1 728 | 0,16 m² (roca, 5 m) | 0 |
| Otra zanja a 1, 1,5 y 3 m, seca si el agua no pasa | 2 592 | 1,5 m² (roca, 5 m) | 0,9 m² (roca, 5 m) |

- En arcilla, grava y limo no falta nada, y solo sobran 0,16 m² junto a una zanja seca.
- El peor caso con otra zanja (6 m de ancho, 17°, a 3 m) está trazado píxel a píxel: casi todo es una cuña en la cresta entre las dos, cerca del extremo, a unos centímetros o decímetros de la línea en que el agua se corta de todos modos. No cuenta como hallazgo.
- Capturas 14-16 miradas: coinciden con lo medido. Dos aguas a distinta altura no las he medido aparte; esa cifra es de la sesión.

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
- Capturas por el usuario; las 01-07 son anteriores a los arreglos y las 11-16, de una escena de prueba. Falta ver en el juego la zanja seca junto a agua y volver a cavar un relleno.
- GPU de la lámina en la GPU mínima.

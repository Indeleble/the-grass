# Propuesta: camino en obras como fantasma del terminado (art-director, borrador)

## 1. El camino terminado hoy (023a/023b, terrain_view.jsonc)
- Franja plana `road_built_colour` #8a847a (gris pardo, luminancia ~0,52) del ancho del dato, con un borde de `road_edge_width_mm` 150. Los datos no dicen de qué color es el borde: la ficha solo pide «franja con borde».
- En obras: `road_in_works_colour` #b89a5c (ocre) más rayas diagonales fijas al mundo cada `road_pattern_step_mm` 1000 (contrato, punto 4). Es justo lo que pide evitar la especificación de caminos: «no deberían parecer bandas geométricas», con «bordes irregulares».
- Contraste flojo de partida: el gris del camino casi coincide con la grava (#9c968a) y la roca (#7d7a75).

## 2. Propuesta (RECOMENDADA): fantasma del terminado, borde firme e interior tenue
- **Mismo dibujo que el terminado**: mismo color, mismo borde y la misma irregularidad cuando exista. Solo cambia la opacidad sobre el sustrato: `mix(sustrato, camino, opacidad)`.
- **Interior al 35 %, borde al 75 %.** Se lee como «aquí irá el camino». La forma (contorno marcado sobre un interior casi vacío, frente a la franja maciza del terminado) lo distingue en escala de grises sin trama. CA-H023b-3 pasa a decir «por forma (interior translúcido con borde), no solo por color».
- **Borde algo más oscuro que el relleno**, en los dos estados (multiplicado por 0,75). Esto da el contraste de luminancia que la grava y la roca no dan por color. Es el cambio que también mejora el terminado.
- **Sin tinte propio.** El fantasma no lleva el ocre: así deja claro que es el mismo camino aún sin hacer. El avance «tramo a tramo» (especificación, «Obra») sale solo, porque cada tramo terminado pasa a `Built` en el campo y se vuelve macizo.
- **Frente al plano pendiente:** el plano sin confirmar es de `interfaz/herramientas-de-trazado`. Va como superposición sin sombreado, con color de herramienta frío (azul o cian) y nodos, y solo con la herramienta abierta. El fantasma está dentro del terreno, recibe la luz y no tiene nodos. El estado de su obra (en cola, confirmado sin empezar, parada, bloqueado) lo cuentan las marcas de obra, que tampoco llevan sombreado.
- **Frente al camino cortado por el agua:** un tramo Cortado es un camino Construido, así que se pinta macizo. Lo distingue su señal de Cortado (barrera o hito, siempre encima), nunca el sombreado del terreno. No se confunde con el fantasma.

## 3. Datos (`data/game/terrain_view/`, presentación, fuera del hash)
Nuevos (son proporciones sin unidad; el sufijo `_fraction` está por confirmar con la convención de `data.md`):
- `road_in_works_fill_opacity_fraction`: 0,35 (rango 0,15–0,6)
- `road_in_works_edge_opacity_fraction`: 0,75 (rango 0,5–1,0; debe ser mayor que la del relleno, y el esquema o la carga lo comprueban)
- `road_edge_shade_fraction`: 0,75 (rango 0,5–1,0; multiplica el color del borde en los dos estados)

Sobran:
- `road_pattern_step_mm`: se quita. Con él se anulan el punto 4 del contrato de la 023b y la posible ampliación de `RoadFieldTile` con un tercer canal.
- `road_in_works_colour`: se quita si se acepta «sin tinte». Si el usuario quiere un matiz cálido, se queda y se mezcla al 30 % como mucho.

Quitar campos obligatorios ya cargados en la 023a es un cambio de esquema: hace falta tocar `TerrainViewBinding`, el esquema y sus tests, y anotar la migración en el informe. Conviene meterlo en la 023b-2 o en una historia de datos previa.

## 4. Riesgos y alternativas
- **Daltonismo:** no depende del matiz (es el mismo color en los dos estados), solo de la opacidad y la forma. Riesgo bajo.
- **Contraste por sustrato:**
  - Arena (#d2b97c) y arcilla (#a0603f): fantasma legible.
  - Grava y roca: el interior al 35 % casi desaparece, y lo sostiene solo el borde oscurecido. Se comprueba con capturas en los cinco sustratos, también en grises.
  - Limo (#7a6a52): es más oscuro que el camino, así que el borde se lee peor. Si falla, se baja `road_edge_shade_fraction`.
- **Noche:** el fantasma recibe la luz y se apaga con ella. Es aceptable porque las marcas de obra sin sombreado siguen ahí, pero hay que comprobarlo en captura de noche.
- **Confirmado sin empezar:** sin verificar si en el campo es `InWorks` o `None`. Lo recomendado es pintarlo ya como fantasma, junto a su marca «en cola» o «confirmado».

Alternativas:
- **A. Fantasma con grano de tierra removida:** ruido fijo al mundo dentro del interior (dos o tres niveles de luminancia). Es más natural y más legible sobre grava, cuesta más de GPU y pide un parámetro de escala del ruido.
- **B. Solo contorno:** interior al 0 % y borde al 80 %. Es el más claro en grises, pero se parece más a un plano de herramienta y menos a un camino.

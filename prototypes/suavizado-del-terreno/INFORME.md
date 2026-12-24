<!--
PROTOTIPO — NO PARA PRODUCCIÓN
Pregunta: ¿se pueden ver rectas las diagonales (zanja, orillas, franjas de arena) sin cambiar las casillas de 2 m y sin engañar sobre lo que la simulación recorre?
Fecha: 2026-12-24
-->
# Prototipo: suavizado del terreno (que la rejilla no se vea)

2026-12-24 · Ruta Godot (proyecto propio en `godot/`, base v1.1) · unas 3 horas · sesión `r744-proto-suavizado`, sin usuario delante.

Origen: capturas `production/informes/capturas/2026-12-24-088c-*` y D37 («la rejilla nunca se ve», `production/informes/decisiones-2026-12-12.md`). Contexto leído: ADR-0017 (D2, D3, D5, D7) y «Bordes que siguen la forma dibujada» de la especificación de terraformación (sin decidir).

## Hipótesis y supuesto arriesgado

- **Hipótesis:** con las mismas casillas de 2 m por debajo, la vista puede enseñar la zanja, las orillas y las franjas de arena con bordes rectos en diagonal; se sabrá si en la captura de una zanja a 45° de una casilla de ancho no se cuenta ningún escalón y si lo que se ve no se aparta de las casillas más de una casilla.
- **Supuesto más arriesgado (probado primero):** que baste con suavizar a partir de las casillas, sin guardar la línea que dibujó el jugador. **Refutado** para lo estrecho (ver resultados).

## Qué se construyó (y qué se cortó)

Una simulación falsa de 128 × 128 casillas de 2 m: un río generado de 3 casillas de ancho con su llanura y su franja de arena (bordes en escalera, como en el juego), y cuatro zanjas dibujadas de una casilla de ancho y 1 m de fondo (a 45°, a 1:2, a 1:5 y media circunferencia; las dos primeras con 0,5 m de agua). Las casillas de cada zanja se tocan por caras, como exige el agua. Sobre esas mismas casillas, cuatro maneras de dibujar:

| Variante | Qué hace | Datos nuevos que necesita |
|---|---|---|
| **Antes** | Lo de hoy: triángulos entre centros de casilla, color mezclado entre casillas, agua por calado de casilla | — |
| **A. Suavizado desde las casillas** | Curva suave (B-spline bicúbica) sobre alturas y colores, en el sombreador. Variante «ancho»: además un desenfoque de 1,5 casillas | Ninguno |
| **B. Bordes desde la línea dibujada** | La zanja se talla y se pinta según la distancia a la línea que trazó el jugador (campo de distancias de 0,25 m, la técnica de los caminos de ADR-0017 D7). El resto, como antes | La línea dibujada, guardada |
| **A+B. Híbrida** | B para lo dibujado y A para lo generado (orillas y arena, que no tienen línea) | La línea dibujada |

En todas menos «antes», el agua se enseña donde su nivel queda por encima del terreno **que se dibuja**: agua y suelo comparten el mismo borde.

**Cortado:** Terrain3D (malla propia de 0,5 m sin niveles de detalle), texturas, sombras, obra a medias (D43), marcas y muros (D44), excavaciones de área (polígonos), cruces de zanjas, zanja que llega al río, anchos menores que la casilla. Nada de eso está probado.

**Capturas:** tomadas con `scripts/capturar.ps1` lanzando el ejecutable de Godot con ventana; están en `capturas/` (22 archivos). Yo he abierto 11 de ellas; las demás se generaron en la misma tanda sin errores pero no las he mirado una a una.

## Capturas (mismo encuadre, antes y después)

Encuadre «zanja» (la de 45°, de cerca):

| Antes | A | A ancho | B | A+B |
|---|---|---|---|---|
| ![](capturas/zanja-0-antes.png) | ![](capturas/zanja-1-A-casillas.png) | ![](capturas/zanja-1b-A-casillas-ancho.png) | ![](capturas/zanja-2-B-linea.png) | ![](capturas/zanja-3c-AB-hibrida-color-ancho.png) |

Encuadre «orilla» (río, llanura y franja de arena):

| Antes | A | B | A+B (alturas y color anchos) | A+B (solo color ancho) |
|---|---|---|---|---|
| ![](capturas/orilla-0-antes.png) | ![](capturas/orilla-1-A-casillas.png) | ![](capturas/orilla-2-B-linea.png) | ![](capturas/orilla-3b-AB-hibrida-ancho.png) | ![](capturas/orilla-3c-AB-hibrida-color-ancho.png) |

Encuadre «general»: `capturas/general-*.png`. B con malla de 0,25 m: `capturas/zanja-2-B-linea-malla025m.png`.

## Resultados

### Lo que se ve

- **A (casillas, sin desenfoque):** la zanja a 45° deja de ser una escalera, pero queda una **banda ondulada** (un bulto por casilla), no una recta. Las orillas y la arena pierden las esquinas pero **se siguen contando los escalones**.
- **A ancho (1,5 casillas):** las franjas de arena y la orilla quedan en curvas limpias, pero **la zanja de una casilla desaparece del todo** (ni surco ni agua). No sirve para lo estrecho.
- **B (línea):** la zanja queda **recta a cualquier ángulo** y la media circunferencia, redonda. Orillas y arena siguen igual que hoy: B no las toca porque no tienen línea.
- **A+B:** zanjas rectas y franjas de arena en curva limpia. La **orilla del río** sigue con escalón suave si solo se suaviza el color (`3c`); queda limpia si también se suavizan las alturas (`3b`), a cambio de que el río se vea más somero de lo que es.
- **Dientes finos de B:** con malla de 0,5 m el borde del agua de la zanja tiene dientes pequeños; con malla de 0,25 m desaparecen (cuesta el doble, ver coste).

### Cuánto se aparta lo que se ve de las casillas (`resultados/fidelidad*.txt`)

Medido en las cuatro zanjas (218 casillas, 872 m² en la simulación; 120 casillas con agua) y en el río (438 casillas con 0,60 m de calado):

| Variante | Fondo de la zanja visto más alto (media / máx.) | Casillas con agua cuyo centro se ve seco | Se ve excavado fuera de las casillas | Casillas excavadas que se ven sin excavar | Calado visto del río |
|---|---|---|---|---|---|
| Antes | 0 / 0 m | 0 de 120 | 427 m² | 4 m² | 0,60 m |
| A | 0,30 / 0,45 m | 0 de 120 | 528 m² | 0 m² | 0,48 m |
| A ancho | 0,70 / 0,85 m | **120 de 120** | 534 m² | 80 m² | 0,21 m |
| B y A+B | 0,32 / 1,02 m | **51 de 120** | 157 m² | 258 m² | 0,60 m (B) · 0,48 m (A+B) · 0,21 m (A+B con alturas anchas) |

Lectura:
- **Hoy ya hay desajuste:** la vista actual enseña excavado medio borde de casilla alrededor (427 m² de más).
- **A no miente sobre dónde, pero sí sobre cuánto:** el fondo se ve 30–45 cm más alto. Con 0,5 m de agua aún se ve; un calado menor que esa subida quedaría tapado por el suelo dibujado (deducido de la cifra; no se capturó un calado menor).
- **B miente en las esquinas de la escalera:** una línea de 2 m en diagonal toca casillas solo por una esquina; la simulación las excava enteras y les pone agua, y la vista no las enseña (51 de 120 casillas mojadas, 258 m²). A 45° la simulación guarda un 40 % más de zanja y de agua de la que se ve. El desajuste total (157 + 258 m²) es del mismo orden que el de hoy (427 m²) y nunca pasa de una casilla, pero es justo el tipo de cosa que pide decidir el usuario (ver preguntas).

### Coste medido

RTX 4070 Laptop, 1600 × 900, mapa de 256 × 256 m entero en pantalla, mediana de 400 fotogramas sin sincronía vertical (`resultados/coste-*.txt`). Tiempo de GPU del fotograma entero (terreno y agua):

| Variante | Malla | GPU, encuadre general | GPU, encuadre zanja |
|---|---|---|---|
| Antes | 2 m (la del juego) | 0,23 ms | 0,28 ms |
| Antes | 0,5 m | 0,53 ms | 0,51 ms |
| A / A ancho | 0,5 m | 0,57 / 0,57 ms | 0,53 / 0,52 ms |
| B | 0,5 m | 0,62 ms | 0,51 ms |
| A+B (las tres) | 0,5 m | 0,60 ms | 0,56 ms |
| B | 0,25 m | 1,24 ms | 1,12 ms |

- **El coste es la malla, no el sombreador:** pasar de 2 m a 0,5 m suma unos 0,3 ms; elegir A, B o A+B suma entre 0 y 0,1 ms, dentro del ruido entre tandas (el reloj de la GPU del portátil varía).
- Preparar los datos en CPU, sin optimizar: campo de distancias de 1024 × 1024 para 35 tramos, 25 ms; alturas «sin zanja» y «fondo» de las 16 384 casillas, 5–9 ms. En el juego iría por teselas como los caminos (ADR-0017 D7 midió 0,045 ms por tesela).
- **No medido:** el coste dentro de Terrain3D ni con sus niveles de detalle. La cifra vale para comparar variantes entre sí, no como presupuesto del juego.

### Qué exigiría cambiar en `src/` (estimación leyendo el código, sin tocarlo)

| | A (casillas) | B (línea) |
|---|---|---|
| Simulación | Nada | **Guardar y publicar la línea dibujada** de cada excavación (hoy el encargo se resuelve a casillas y la línea se pierde); entra en el guardado |
| Sombreador del terreno (`terrain_surface.gdshader`) | Muestreo bicúbico del color y de la altura | Leer un campo de distancias y tallar y pintar con él (ya lo hace para caminos según ADR-0017 D7) |
| Subida de datos (`TerrainBlockImages`, `TerrainUploader`) | Solo para el desenfoque ancho: cada bloque necesita un margen de sus vecinos | Teselas de distancia por trozo, como `RoadTileTextures`; y las alturas «sin zanja» y «fondo» |
| Agua (`water_surface.gdshader`) | Enseñar el agua contra el terreno dibujado, no contra el calado por casilla | Igual |
| Malla | **Más vértices que uno por casilla** cerca de la cámara (0,5 m; 0,25 m para B sin dientes). Con Terrain3D no está comprobado cómo | Igual |
| Lo que se apoya en el suelo | `TerrainHeightSampler` (bilineal) dejaría de coincidir con lo dibujado | Igual |
| Decisiones escritas | — | ADR-0017 D5 dice que la acequia es una malla aparte; tallar en el sombreador es otra vía y pide nota o ADR |

### Qué no resuelve cada una

- **A:** no da rectas: ondas en lo estrecho y escalones suaves en lo ancho; el desenfoque que limpia la arena borra la zanja. Sube el fondo visible.
- **B:** nada de lo generado (orillas, arena). Las casillas de esquina que la simulación excava y la vista no enseña. Qué pasa con la línea si después se excava encima, se rellena o cambia el terreno por otra causa. Excavaciones de área, obra a medias, cruces: sin probar.
- **A+B:** hereda lo de B para lo dibujado; la orilla del río solo queda limpia suavizando también las alturas, y entonces el río se ve más somero (0,21 m de 0,60 m con 3 casillas de ancho; un río más ancho perdería menos, sin medir).

## Observaciones (debrief)

Nadie ha mirado el prototipo: no hay respuestas del usuario. Las frases de «lo que se ve» son mías, a partir de las capturas que abrí.

## Veredicto: PENDIENTE DEL USUARIO (NOT ASSESSED — construido, sin revisar)

**Recomendación (aplicada en las capturas `3c`, marcada como recomendada, no decidida):** **A+B**. La línea dibujada para todo lo que traza el jugador (misma técnica de campo de distancias que los caminos) y suavizado desde las casillas para lo generado, con el color suavizado ancho y las alturas con la curva suave sin desenfoque. Motivos: es la única que da rectas en la zanja; A sola no cumple D37 y A ancho borra la zanja; el coste lo marca la malla y es igual para todas.

## Qué se aprende para el diseño

- Suavizar casillas no basta para D37 en nada que mida una o dos casillas: **hace falta conservar la línea dibujada**.
- Una zanja «de una casilla» en diagonal ocupa en la simulación un 40 % más que su ancho nominal. Mientras la vista la enseñe recta y de 2 m, habrá casillas con agua que no se ven.
- El agua debe recortarse contra el terreno que se dibuja; si se recorta contra las casillas, vuelve la escalera aunque el suelo esté liso.
- Lo ancho y generado (arena) admite un suavizado amplio sin engaño apreciable (el borde se mueve menos de una casilla); lo que tiene fondo y agua (río) no, porque pierde calado a la vista.

## Preguntas abiertas

- `[PREGUNTA: aplicada la recomendada, A+B]` ¿Vale A+B, o se prefiere solo B dejando orillas y arena para más adelante?
- `[PREGUNTA]` Casillas de esquina: ¿se acepta que la simulación tenga agua en casillas que la vista no enseña (hasta una casilla), se ensancha lo que se ve en las diagonales, o se cambia cómo se pasa la línea a casillas? Es diseño de terraformación, no de dibujo.
- `[PREGUNTA]` Orilla del río: ¿color suave y escalón leve (`3c`), u orilla limpia y río que se ve más somero (`3b`)? Otra vía sin probar: que el generador publique el contorno del río y de la arena como una línea más.
- `[PREGUNTA]` ¿La línea dibujada se guarda para siempre con el terreno, y qué la borra (rellenar, excavar encima, erosión)?
- `[PREGUNTA]` Cómo conseguir más vértices cerca de la cámara con Terrain3D 1.1.0: pregunta técnica, pide `/spike` antes de cualquier historia.

## Destino

Veredicto pendiente: las filas son propuestas, ninguna está adoptada.

| Id | Decisión | ADR o especificación (ruta:ancla) | Épica | Historia(s) | Estado |
|---|---|---|---|---|---|
| S1 | Lo dibujado se enseña a partir de la línea dibujada, con campo de distancias por teselas | `docs/40-decisiones/adr-0017-render-del-terreno.md` D5 y D7 (nota o ADR nuevo); `docs/10-sistemas/mundo/terraformacion/especificacion.md:621` «Bordes que siguen la forma dibujada» | `production/epics/render-del-terreno-y-camara.md` | — | `[PREGUNTA]` pendiente del usuario |
| S2 | La simulación guarda y publica la línea dibujada de cada excavación | `docs/10-sistemas/mundo/terraformacion/especificacion.md:621` | `production/epics/terraformacion.md` | — | `[PREGUNTA]` pendiente del usuario |
| S3 | Lo generado (arena, orillas) se suaviza desde las casillas: color ancho, alturas con curva suave | `docs/40-decisiones/adr-0017-render-del-terreno.md` D3 (pintura del terreno) | `production/epics/render-del-terreno-y-camara.md` | — | `[PREGUNTA]` pendiente del usuario |
| S4 | El agua se recorta contra el terreno dibujado | `docs/40-decisiones/adr-0017-render-del-terreno.md` D5; render del agua | `production/epics/render-del-terreno-y-camara.md` | — | `[PREGUNTA]` pendiente del usuario |
| S5 | Parámetros propuestos para `data/` (presentación): desenfoque del color 1,5 casillas; semiancho del fondo 0,7 m y de la boca 1,3 m para zanja de 2 m; campo de distancias a 0,25 m; malla fina 0,5 m (0,25 m sin dientes) | — | — | — | `[PREGUNTA]` valores orientativos, sin decidir |
| S6 | Casillas de esquina: qué se hace con el agua que la vista no enseña | `docs/10-sistemas/mundo/terraformacion/especificacion.md:621` | `production/epics/terraformacion.md` | — | `[PREGUNTA]` |
| S7 | Suavizado solo desde las casillas (A sola) como solución de D37 | — | — | — | D — motivo: no da rectas y el desenfoque que limpia la arena borra la zanja de una casilla |
| S8 | Más vértices cerca de la cámara con Terrain3D | `docs/40-decisiones/adr-0017-render-del-terreno.md` D6 | — | — | `[PREGUNTA]` pide `/spike` |

## Notas para la principal

- Base copiada: v1.1 (`BASE-VERSION.txt`). Se quitó `TerrainView.cs` de la copia. Sin propuestas de cambio para `prototypes/base/`.
- **No se ha editado `prototypes/indice.md`:** falta la fila de `suavizado-del-terreno` (veredicto PENDIENTE DEL USUARIO, Destino incompleto).
- Repetir las capturas: `pwsh -NoProfile -File prototypes\suavizado-del-terreno\scripts\capturar.ps1` (abre ventanas de Godot y las cierra solo; unos 2 minutos).

# Spike: suavizado del terreno sobre Terrain3D

2026-12-28 · sesión `r1091-spike-suavizado`, sin usuario delante · parte de [suavizado-del-terreno](../suavizado-del-terreno/INFORME.md) (A+B, PROCEED).

## Pregunta
¿Funciona el sombreador de la segunda vuelta (zanja, orilla y agua con bordes según la línea dibujada) sobre el Terrain3D del juego, a qué coste, y qué hay que cambiar en render, publicación y simulación?

## Criterios (escritos antes de construir y de medir)

| Id | Métrica | Cómo se mide | Criterio y de dónde sale |
|---|---|---|---|
| K1 | Compila y dibuja sobre Terrain3D 1.1.0, con hierba y caminos del sombreador del juego | Copia de `terrain_surface.gdshader` con los cambios; captura | Sí o no |
| K2 | Desvío del borde de la zanja respecto a la recta dibujada, en zanjas de 2, 4 y 8 m a 45° y 1:2 | Captura cenital sin perspectiva; en cada fila de píxeles, distancia del borde visto a su recta ajustada | Máximo ≤ 0,25 m (la mitad de la muestra del campo de distancias, 0,5 m; umbral mío, el prototipo no fijó ninguno). «Antes» se mide igual |
| K3 | GPU del fotograma: terreno + lámina de agua, 1920 × 1080 | `ViewportGetMeasuredRenderTimeGpu`, mediana y p95 de 300 fotogramas, 3 pasadas intercaladas | Terreno ≤ 2 ms (ADR-0017, «Rendimiento»). El aumento sobre «antes» se da como dato |
| K4 | CPU de rehacer lo que cambia al excavar (un trozo de 32 m) | Cronómetro, mediana y máximo de 200 | ≤ 2 ms por fotograma en subidas (ADR-0017 D3) |
| K5 | De lejos y de medio lejos: sin costuras ni zanjas que desaparezcan de golpe | Capturas a 150 y 600 m | A ojo |
| K6 | Fidelidad: tierra y agua que se ven frente a las de las casillas | Integración numérica en CPU | Dato; decide el usuario |

**Variantes:** «antes» (los dos sombreadores del juego sin tocar); **pintada** (malla sin hundir, color y agua por píxel); **tallada** (la malla se hunde, con la teselación propia de Terrain3D a 0,5 y 0,25 m); **relieve** (malla sin hundir; el píxel recorre el rayo de la cámara hasta el fondo calculado, propuesta nueva de este spike). **Orilla del río:** antes y suavizada.

**Lista cerrada:** solo lo de la tabla, 3 pasadas como máximo por medida. Una sola ventana de Godot, que hace capturas y medidas y se cierra sola.

## Veredicto: PROCEED (técnico) — funciona sobre Terrain3D con una variante nueva, «relieve»

Falta que el usuario mire las capturas. En una frase: el terreno se sube **sin la zanja**, y el sombreador la talla píxel a píxel siguiendo la línea dibujada; el agua la dibuja entera la lámina que ya existe, recortada contra esa misma forma.

![Antes y después](capturas/1-antes-y-despues.jpg)

- La vía «pintada», recomendada en el prototipo, también da bordes rectos, pero sin hueco real. «Relieve» la mejora: con la cámara baja se ve el fondo y la orilla cercana tapa lo que debe.
- Hundir la malla queda descartado: la teselación de Terrain3D existe (`tessellation_level`, contesta a la fila S8 del prototipo), pero a 0,5 y 0,25 m siguen los dientes en la orilla y a la malla le falta un trozo cerca de la cámara (sin investigar).

## Resultados

Máquina: portátil del desarrollador, RTX 4070 Laptop, Godot 4.7.2, Forward+. Datos en `resultados/`.

| Id | Resultado | ¿Cumple? |
|---|---|---|
| K1 | Compila y dibuja con la hierba del juego y la textura del agua compartida como en el juego (`Texture2Drd`). **Los caminos no se han dibujado** en la escena: su código sigue en el sombreador, sin comprobar junto a una zanja | Sí, salvo caminos |
| K2 | Desvío máximo del borde: **0,02 m** (relieve con lámina), 0,04 m la peor de las demás. Hoy, hasta **0,87 m**; en las de 4 y 8 m a 45° hoy ya sale recto (≤ 0,08 m), y los dientes aparecen en otros ángulos (hasta 0,43 m con 8 m de ancho a 1:2) | Sí |
| K3 | Solo terreno, con sombras: **1,95 ms** en el peor encuadre (hoy 1,19). Con la lámina: 2,04 ms (hoy 1,28) | Sí, muy justo |
| K4 | Rehacer una tesela: mediana 1,29 ms, **máximo 3,75 ms**. Subirla, 0,02 ms. Suelo sin excavar de un trozo, 0,06 ms (máx. 0,10). Código sin optimizar y en Debug | Mediana sí, máximo no |
| K5 | A 150 y 600 m las zanjas salen continuas y sin costuras. Hoy, a 600 m, se ven a trozos | Sí, a ojo |
| K6 | Tabla de abajo | Dato |

**GPU por encuadre** (terreno + lámina, 1080p, mediana de 3 pasadas, ms):

| Encuadre | Hoy | Relieve sin escribir profundidad | **Relieve con lámina (propuesta)** | Aumento |
|---|---|---|---|---|
| Normal, 150 m | 1,42 | 1,60 | **1,83** | +0,41 |
| Cerca, zanja de 8 m | 1,28 | 1,44 | **2,04** | +0,77 |
| Rasante | 1,16 | 1,30 | **2,02** | +0,86 |
| Lejos, 600 m | 1,28 | 1,38 | **1,51** | +0,23 |

El extra de cerca viene de escribir la profundidad del píxel, y **no es opcional**: sin ella, un muro dentro de la zanja (la presa del MVP) desaparece ([captura](capturas/3-muro-dentro-de-la-zanja.jpg)). Quitar el tallado de los mapas de sombra ahorra 0,2 ms cerca, pero deja el agua y el muro a oscuras: descartado. La GPU mínima no está medida.

**Fidelidad** (lo que se ve frente a lo que guarda la simulación):

| Zanja | Tierra vista | Agua vista | Casillas con agua cuyo centro se ve seco |
|---|---|---|---|
| 2 m a 45° / 1:2 | 75 % / 78 % | 67 % / 71 % | 0 de 41 / 0 de 31 |
| 4 m a 45° / 1:2 | 89 % / 88 % | 92 % / 86 % | 0 de 63 / 0 de 54 |
| 8 m a 45° / 1:2 | 91 % / 94 % | 93 % / 100 % | 0 de 133 / 0 de 101 |

**Defectos vistos en la propuesta:** la sombra de la orilla sobre el agua sale con algún corte escalonado; el fondo de la zanja se nota dentro del río en la boca; el límite entre hierba y grava sigue con escalones.

**Límites de la prueba:** escena sintética de 2 × 2 km con una sola región. Sin probar: caminos junto a zanjas, obra a medias (D43), rellenos y áreas, zanjas solapadas con fondos muy distintos, ladera fuerte y extremos planos (aquí son redondos; en el juego la banda acaba recta). La captura del usuario no se ha reproducido en su partida.

**Cambio de plan durante la medida:** el agua pintada en el terreno se cruzaba con la lámina en la boca del río y no dejaba ver objetos dentro de la zanja. Por eso se añadieron las variantes con profundidad y con lámina. Los criterios no se han movido.

## Qué hay que cambiar

| Parte | Hoy | Cambio |
|---|---|---|
| Simulación | `CommandOf` convierte el trazo en casillas y pierde la línea | El encargo guarda la forma (eje, ancho y cota del fondo). Precedente: la línea del muro, terraformación 050c. Sube la versión del comando y del guardado, y cambia el hash |
| Publicación | Un encargo terminado se publica sin huella o no se publica | Publicar las formas también después de terminar |
| Presentación | Solo hay campo de distancias de caminos | Campo de lo excavado (distancia y cota), con el mismo esquema de teselas; y alturas, color y hierba «sin excavar» rellenadas desde los lados |
| Terreno | Pinta por casilla | Tallar por píxel y escribir la profundidad |
| Lámina de agua | Calado por casilla | Calado = nivel − suelo dibujado; el nivel se extiende desde las casillas mojadas |
| Orilla del río | Alturas por casilla | Suavizar al subir, con la lista de casillas de cauce. La generación ya la tiene (`InitialStaticWater.Channel`), pero no se publica |

Las partidas guardadas antes del cambio no tienen línea: sus zanjas se seguirán viendo como hoy.

## Propuesta de nota sobre ADR-0017 (no hace falta un ADR nuevo)

> **Bordes que siguen la forma dibujada (D37).** (1) Lo excavado con una forma se dibuja con un campo por teselas, con el esquema de D7: distancia con signo al borde dibujado y cota del fondo, cada 0,5 m. (2) A Terrain3D se le sube el suelo sin excavar en esas casillas (altura, color y hierba); el sombreador recorre el rayo de la cámara hasta el talud o el fondo y escribe su profundidad. (3) La lámina sigue siendo la única que dibuja agua y recorta su borde contra la misma forma. (4) D2 cambia en un punto: en lo excavado, la altura dibujada deja de ser la de la casilla; lo que se apoya en el suelo lee la altura de la forma. (5) D5 no cambia: la acequia de menos de 2 m sigue aparte. (6) Alternativas descartadas: hundir la malla teselada (dientes) y pintar sin relieve (sin hueco, y tapa los objetos de dentro).

También piden nota ADR-0010 (publicar las formas) y ADR-0012 (versión del guardado).

## Cambio propuesto a la especificación (`mundo/terraformacion`, vía `/propagate-design-change`)

En «Pendiente de arquitectura», el punto «Bordes que siguen la forma dibujada» pasa a decidido para la zanja, y se añade a los requisitos visuales, junto a D37:

> Un encargo de excavar conserva la forma dibujada (línea, ancho y fondo). La zanja y su agua se ven con esa forma; la simulación sigue excavando casillas enteras, así que en diagonal guarda algo más de tierra y de agua de la que se ve. La forma vale en cada casilla mientras su suelo siga en la cota de ese fondo: si se rellena, se excava más hondo o cambia por otra causa, esa parte se deja de dibujar con ella.

## Historias propuestas, en orden

Archivos de producción contados leyendo el código de hoy; hay que confirmarlos al escribir cada ficha. Nada cambia en pantalla hasta la 7.

| N.º | Historia | Tipo | Archivos |
|---|---|---|---|
| 1 | El encargo guarda la forma dibujada | Lógica | 5: `ConfirmWorkOrder`, su códec y su manejador, `WorkOrders`, `WorkOrders.Saving` |
| 2 | El plano rellena la forma y la publicación la conserva al terminar | Lógica | 4: `TerraformingPlanEvaluator`, `PublishedEarthworks`, `EarthworksPublisher`, `WorkOrders.Roads` |
| 3 | Campo de lo excavado por teselas (manda el fondo más bajo; se recorta donde la casilla ya no está a esa cota) | Lógica | 3 nuevos en `Presentation/View` |
| 4 | Suelo sin excavar: altura, color y hierba | Lógica | 4: uno nuevo, `ValleyTerrainFeed`, `TerrainUploadPump`, `GreeneryFeed` |
| 5 | Datos de aspecto: talud, pie, muestra y margen | Datos | 3: `terrain_view` (datos y esquema) y `TerrainViewBinding` |
| 6 | El terreno talla la zanja por píxel | Visual | 5: `terrain_surface.gdshader`, `Terrain3DView`, `ITerrainView`, texturas y enlace nuevos |
| 7 | La lámina sigue la forma, montaje en el valle y medida de GPU | Visual | 4: `water_surface.gdshader`, `WaterSurfaceView`, `ValleyView`, `ValleyTerrainFeed` |
| 8 | Cursor, marcas y muros se apoyan en la altura dibujada | Integración | 3: `TerrainHeightSampler`, `TerrainPicker`, `TrenchOverlay` |
| 9 | Publicar las casillas de cauce | Lógica | por contar |
| 10 | Orilla y franjas de arena suaves | Visual | por contar |

La 6 pide revisión de `godot-shaders-specialist`. **Condición de la 7:** terreno ≤ 2 ms en el valle real; si se pasa, primero se prueba a tallar solo en una malla de tapa sobre las zanjas (idea sin medir).

## Preguntas para el usuario

- `[PREGUNTA: aplicada la recomendada, sí]` ¿Vale el aspecto de la columna derecha (relieve con talud de 45°)?
- `[PREGUNTA: aplicada la recomendada, no ensanchar]` Una zanja de 2 m en diagonal enseña 2 m, aunque así se ve el 67 % de su agua. La otra opción es dibujarla más ancha (hasta 2,8 m a 45°).
- `[PREGUNTA: aplicada la recomendada, zanjas primero]` ¿La orilla del río (9 y 10) entra en el MVP detrás de las zanjas?

## Destino

| Id | Decisión | ADR o especificación (ruta:ancla) | Épica | Historia(s) | Estado |
|---|---|---|---|---|---|
| T1 | El encargo guarda y publica la forma dibujada (S2 del prototipo) | `docs/10-sistemas/mundo/terraformacion/especificacion.md:621`; notas en ADR-0010 y ADR-0012 | suavizado-del-terreno | propuestas 1 y 2 | B — epica aplazada: suavizado-del-terreno |
| T2 | Campo de lo excavado por teselas y suelo sin excavar (S1) | `docs/40-decisiones/adr-0017-render-del-terreno.md` D2, D3 y D7 | suavizado-del-terreno | propuestas 3 y 4 | B — epica aplazada: suavizado-del-terreno |
| T3 | El terreno talla por píxel y escribe la profundidad (S1, S9) | `docs/40-decisiones/adr-0017-render-del-terreno.md` D7 | suavizado-del-terreno | propuesta 6 | B — epica aplazada: suavizado-del-terreno |
| T4 | La lámina dibuja toda el agua contra la misma forma (S4) | `docs/40-decisiones/adr-0017-render-del-terreno.md` D7 | suavizado-del-terreno | propuesta 7 | B — epica aplazada: suavizado-del-terreno |
| T5 | Parámetros: talud 1:1, pie 0,3 m hacia dentro, muestra 0,5 m, margen 6 m, 12 pasos de rayo como máximo (S5) | `docs/40-decisiones/adr-0017-render-del-terreno.md` D7 | suavizado-del-terreno | propuesta 5 | B — epica aplazada: suavizado-del-terreno |
| T6 | Lo que se apoya en el suelo lee la altura dibujada | `docs/40-decisiones/adr-0017-render-del-terreno.md` D2 | suavizado-del-terreno | propuesta 8 | B — epica aplazada: suavizado-del-terreno |
| T7 | Orilla y arena: suavizado al subir, desenfoque de 1,2 casillas del cauce y 1 del color (S3) | `docs/40-decisiones/adr-0017-render-del-terreno.md` D3 | suavizado-del-terreno | propuestas 9 y 10 | B — epica aplazada: suavizado-del-terreno |
| T8 | No ensanchar en diagonal (S6), `[PREGUNTA]` con la recomendada | `docs/10-sistemas/mundo/terraformacion/especificacion.md:621` | suavizado-del-terreno | propuesta 3 | B — epica aplazada: suavizado-del-terreno |
| T9 | Más vértices con la teselación de Terrain3D (S8) | — | — | — | D — motivo: quedan dientes a 0,5 y 0,25 m y falta un trozo de malla |
| T10 | Agua pintada en el terreno | — | — | — | D — motivo: se cruza con la lámina y no deja ver objetos dentro de la zanja |
| T11 | Rellenos y áreas, taludes de caminos, obra a medias (D43) con la forma dibujada | `docs/10-sistemas/mundo/terraformacion/especificacion.md:621` | suavizado-del-terreno | sin historia, sin probar | B — epica aplazada: suavizado-del-terreno |

## Para repetirlo
Base copiada: v1.1. `scripts/medir.ps1` (unos 3 minutos, ventana fuera de la pantalla). Las hojas de `capturas/` salen de `scripts/hoja.py`. Los sombreadores `*_game.gdshader` son copias de los del juego en `8d27ad02f`; lo añadido está en `godot/shaders/dug_field.txt` y en `Main.cs`.

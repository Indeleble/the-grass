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

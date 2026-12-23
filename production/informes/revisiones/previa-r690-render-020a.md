---
tipo: revision-previa
fecha: 2026-12-23
sesion: r695-previa-020a
rama-revisada: sesion/r690-render-020a
historia: 020a (faldón y borde del mapa)
estado: aprobada
---

# Revisión previa: sesion/r690-render-020a (020a)

Veredicto: APROBADA
Hallazgos abiertos: 0

## Paso 1: filtro sin modelo
- `comprobar-premisas.ps1` sobre `src/Game/Terrain` y `src/Game/Valley` de la rama: sin hallazgos.
- `comprobar-deuda.ps1 -Rama sesion/r690-render-020a`: no toca deuda abierta.
- Batería: solo cambia `src/Game` (sin tests nuevos); se da por buena la de la ficha (67 superadas en Presentation.Tests). No se ha vuelto a compilar.
- **Capturas: no hechas.** `run_project` sobre `r690-render-020a/src/Game` pide una confirmación que, sin usuario, se cancela. Los bordes a 100, 400 y 1000 m siguen pendientes.

## Paso 2: lo que se pidió vigilar
- **Devanado con `CullMode.Back`: correcto.** Lo he comprobado con el producto vectorial de los dos triángulos de cada tira (N, S, O, E): todos dan −Y, es decir, sentido horario visto desde arriba, que es la cara delantera de Godot. Las cuatro tiras miran hacia arriba y coinciden con la normal `Vector3.Up`.
- **Arreglos posteriores a la revisión de sombreadores:** `outside` y el salto del `mix` con `ground_level` reproducen lo que hace Terrain3D con fondo NONE. El uniforme `_background_mode` está declarado (`terrain_surface.gdshader:61`) y se fija por propiedad y por nombre. El resto, en los hallazgos.
- **Reservas por fotograma: ninguna.** `ValleyView.BuildSkirt` crea el faldón una sola vez y luego solo comprueba `_skirtSource is null`.
- **`ground_level` del diagnóstico r679 (causa B):** **resuelve la caída aguas arriba.** Con el modo 0 ya no hay mezcla hacia `ground_level` (`:268`), así que el terreno de z=0 no baja de 5,4 m a 0. **Cambia la hipótesis de aguas abajo:** ningún vértice de fuera arrastra ya el terreno hacia 0, porque se descarta. A cambio sale el hueco del hallazgo 1, que solo llega dentro del mapa con un LOD de 64 celdas o más. Queda fuera de la 020a la tercera ficha del diagnóstico, en su parte de agua: `water_surface.gdshader` recorta en [0, mapa], pero el terreno empieza en `cell/2`. En z=0 queda una franja de agua de 1 m sobre el faldón, con un pequeño escalón. Es menos grave que antes (ahora hay suelo debajo), pero la ficha H-render-borde-del-agua sigue haciendo falta, reducida a `water_surface.gdshader`.

## Hallazgos

### 1. Serio (por lectura, falta captura): hueco entre el terreno y el faldón en los bordes E y S con LOD grueso
`terrain_surface.gdshader:243,250` y `MapSkirt.cs:36-37`.
- **Qué pasa:** el vértice se descarta según `start_pos`, que en el nivel k del clipmap cae en múltiplos de 2^k celdas. Las regiones miden 1024 y el área dibujada 2048 celdas, así que el vértice 2048 queda fuera y se descarta. En el nivel k, el último vértice dentro es el 2048−2^k, y desaparece el triángulo que llega hasta 2048.
- **Consecuencia:** el terreno acaba en (2048−2^k)·2+1 m y el faldón empieza en 4095 m. Queda un hueco de 2^(k+1)−2 m sin geometría, por el que se ve el fondo: 2 m en LOD1, 14 m en LOD3 y 62 m en LOD5. Es justo la «línea» que la historia quiere quitar, y crece con la distancia (400 y 1000 m).
- **N y O no tienen hueco:** el vértice 0 es múltiplo de cualquier 2^k. Sí puede haber grietas finas: el faldón lleva un vértice por celda en la costura y el terreno, en LOD grueso, interpola entre vértices separados. Hay que mirarlo en la captura.
- **Escenario:** semilla `development`, cámara a 400 m mirando el borde este o el sur. Hay una banda del color de fondo entre el margen de D125 y el faldón.
- **Arreglo propuesto:** en E y S, la línea interior del faldón empieza en el borde del mapa, `(WidthCells−0,5)·cell`, dentro del margen de 48 celdas, que ya está a la altura de la celda del borde. Así se tapan los huecos hasta LOD5. Para no pelear en profundidad con el margen, el faldón va unos centímetros por debajo; esa constante técnica se justifica en un comentario. Alternativa: solapar 2^lods celdas. Se comprueba con captura a 100, 400 y 1000 m.

### 2. Menor: el comentario del respaldo de las normales no dice lo que hace el código
`terrain_surface.gdshader:6-7,439-441,564-567`.
- **Qué pasa:** el comentario dice que la vecina que falta «toma la altura del propio punto». En realidad toma la altura de la vecina opuesta (`h[2]`, `h[1]`, `h[0]`), y la pendiente perpendicular al borde sale 0 en la primera celda.
- **Consecuencia:** hay una banda de 2 m iluminada como si fuera llana en N y O. Casa con el faldón, que es llano, así que puede ser intencionado. En ese caso basta con corregir el comentario. Si no, se usa `h[3]` (diferencia de un solo lado).

### 3. Menor: el faldón estático solo está anotado en la ficha
`MapSkirt.cs`, `ValleyView.cs:189-201`. El faldón no se rehace si el terreno se reconstruye ni si cambia el color de las celdas del borde. Es aceptable hoy, pero tiene que entrar en `production/informes/deuda-tecnica.md` con consecuencia, disparador y los archivos exactos, para que `comprobar-deuda.ps1` lo vigile (regla 4 de deuda).

### 4. Menor: índice de trozo duplicado
`MapSkirt.cs:82-85` repite el cálculo de `TerrainHeightSampler.cs:79` (fila y columna a trozo e índice). Hay que sacarlo a un ayudante común o reutilizar el del muestreador, en un commit `refactor(...)` aparte.

## Para cerrar
- **Antes de integrar:** arreglar 1 a 4 en la rama y repasar solo lo cambiado.
- **Sigue pendiente del usuario (no cuenta como hallazgo):** las capturas CA-H020a-1, -3, -4 y -5, y el sRGB y la rugosidad en la costura.

## Repaso r699 (d56e1e61..d0aa95dc, solo lo cambiado)
- **1 cerrado** (`849dbb0a`): E y S arrancan en `(WidthCells-0,5)·cell`, dentro del margen y 0,02 m por debajo. Con 2000 celdas de mapa y 2 m, el borde está en 3999 m; el terreno llega a 4096-2^(k+1)+1 m (4033 en LOD5): cubierto hasta LOD5, y LOD6 queda más allá de los 1000 m de vista. El devanado no cambia (`facesUp` depende solo de inner/outer, igual que antes). N y O intactos.
- **2 cerrado** (`b2008e20`): el comentario del shader ya dice «vecina opuesta», como el código.
- **3 cerrado** (`d0aa95dc`): TD-534 con consecuencia, disparador y archivos exactos.
- **4 cerrado** (`d95448c8`): `ChunkOf`/`IndexInChunk` en `TerrainHeightLayout`, usados por muestreador y faldón; la aritmética es la misma. Commit `refactor` aparte.
- No recompilado: solo lectura del diff.
- **Pendiente de la ficha (no es hallazgo):** capturas a 100, 400 y 1000 m (comprobar sin banda ni z-fighting en E y S), CA-H020a-1, -3, -4, -5, sRGB y rugosidad en la costura.

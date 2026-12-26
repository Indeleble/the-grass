# Revisión previa: r862-render-039b (`main...sesion/r862-render-039b`, `452ab991`)

> **Fecha**: 2026-12-26 · **Sesión**: r866 (solo lectura, sin `dotnet`, juego ni subagentes) · **Pasada**: 1.ª, completa
> **Historias**: render 039b (línea de visión en el borde) y 043 (reservas por fotograma en reposo)

Veredicto: CON DEFECTOS
Hallazgos abiertos: 3
Deuda solucionable pendiente: 2 (H2 y H3)

## Filtro sin modelo
- `comprobar-premisas.ps1` sin hallazgos; `comprobar-historia.ps1 -Rama`, 2 historias sin problemas; `validar-docs.ps1`, 0 errores y 0 avisos; `comprobar-deuda.ps1`, solo TD-485 y TD-490 por carpeta, sin relación.
- Tests y build: **no los he ejecutado**. En el registro de la sesión, su última pasada en limpio da build sin avisos y rápidas 2547 y 10077, 0 fallan.
- Las cifras de H1 y H2 salen de una réplica en Python de `HeightAt` y `ClearPitchDeg` (celdas de 2 m, mapa de 4 km), no del juego.

## Hallazgos

### H1 · serio · abierto: el corte en el borde pierde la regla 5 (confirmado)
- **Dónde**: `src/Presentation/Camera/LineOfSight.cs:51-53` (`along <= toEdgeM`) y `:67-77` (`DistanceToEdgeM`, que toma el **primer** lado que se cruza).
- **Por qué es real**: fuera del mapa `HeightAt` da la altura de la celda del borde más cercana, y el faldón dibuja esa misma altura hasta 20 km. En una salida oblicua esa altura sigue cambiando. `CameraConstraints.IsClear` no lo compensa: solo mira el suelo bajo la cámara.
- **Escenario**: loma de 30 m que llega al borde oeste (cresta en z = 2100), pivote en (10, 2000), distancia 200 m, inclinación pedida 10°:

| Rumbo | Antes (`main`) | Rama | Faldón por encima de la línea de visión, en la rama |
|---|---|---|---|
| 20° | 15,6° | 10° | 10,9 m |
| 30° | 14,4° | 10° | 9,3 m |
| 45° | 11,9° | 10° | 4,8 m |
| 0° y 90° (paralelo y perpendicular al borde) | 16,6° y 10° | igual | 0 |

- **Consecuencia**: el terreno tapa el pivote y no sale «vista limitada por el suelo». La regla 5 es un límite duro de una especificación aprobada, así que no es una pregunta para el usuario: se arregla.
- **Arreglo** (mismo archivo): parar donde el suelo **deja de cambiar**, no donde acaba el mapa. Es el **mayor** de los dos cruces, uno por eje. Un eje con |dirección| ≤ `RoundingM` no cuenta, o el seno de media vuelta (1e-16) alargaría el recorrido sin fin. Más allá la altura es constante (también el techo de agua, que se recorta igual por trozos), y entre dos extremos libres nada corta.
  - Comprobado en la réplica: diferencia 0 con `main` en 3000 vistas al azar junto a los bordes este y oeste, y en perpendicular conserva el ahorro (10 muestras en vez de 196).
  - `ClipToSide` mezcla los dos ejes y ya no sirve aquí: devolverlo a `private` en `TerrainPicker.cs:55`. Sobra también el ensanchado de los lados.
  - De paso, el tercer parámetro del constructor es redundante: `ground.Layout` ya lo tiene `ground`.
- **Tests antes** (TDD): el escenario de la tabla a 20°, 30° y 45°, con el oráculo `Sees` de `LineOfSightTests`; uno con pivotes al azar junto a los cuatro bordes; y que en perpendicular y pasada la esquina se deja de muestrear. Los actuales no lo ven: los del borde usan suelo llano y los `Ca12` parten del centro.
- **Ficha 039b**: reescribir CA-H039b-1 y -2 («deja de muestrear donde el suelo ya no cambia»), retirar la `[PREGUNTA]` y corregir el comentario de `LineOfSight.cs:37` («Beyond the edge of the map there is no ground to look across»), que es falso.

### H2 · menor · abierto: el paso de media celda se salta crestas, y más de lo que dice la ficha
- **Dónde**: `LineOfSight.cs:51-53`; ficha 039b, «Desviaciones y pendientes», segunda viñeta. Ya estaba en `main`, pero está en el archivo que toca la rama y se apunta sin destino.
- **Escenario**: resalte de 5 m y una celda de ancho a 40 m del pivote, distancia 200 m. La cresta tapa hasta **1,20 m** por encima de la línea, no «unos decímetros». Al mover el pivote 1 m, la inclinación oscila entre 5,4° y 6,95°.
- **Arreglo**: muestrear además los cruces del recorrido con las líneas de centros de celda, donde se dobla el suelo (lo que hace `TerrainPicker.NextLine`). En la réplica, a 0° y a 27°, el corte baja a 0 m y la oscilación, a menos de 0,2°. Test con ese resalte y varios desplazamientos del pivote dentro de la celda. Cabe en los mismos archivos; el coste no lo he medido.

### H3 · menor · abierto: el fotograma de 18 640 B de la ruta con rueda queda sin destino
- **Dónde**: ficha 043, «Verde final», última parte: «no se ha localizado». Es anterior a la rama y está fuera de sus criterios (mediana en reposo).
- **Arreglo**: localizarlo con el mismo método de la 043 (apagar nodo a nodo) y corregirlo o escribir por qué es del motor. Si toca archivos fuera de la rama, ficha `Lista` enlazada desde la 043.

## Hook `tests-al-terminar`: no afectó a nada de la rama
- **Qué pasó**: se disparó al cerrar dos turnos de espera (hasta las 15:50:39 y las 15:53:58), porque había `.uid` sin commit de la importación de Godot en `src/Game`. Lanzó `dotnet test` a la vez que el de la sesión y los dos se bloquearon archivos en `bin/` (MSB3026 y MSB3027).
- **Por qué no afecta**: solo ejecuta tests, no edita ni hace commits; el último commit es de las 15:47:48, anterior a los dos; no bloqueó ningún cierre. La sesión descartó las dos pasadas y repitió build y tests en limpio (15:54:51 a 15:57:38). Las medidas de bytes de la 043 también son anteriores.
- La rama no añade ningún `.uid` ni `.import`, y su árbol está limpio.

## Visto y correcto
- **043**: `Axis` con máscaras equivale a `HasFlag`, porque todos los valores de `CameraMoves` son de un bit. `GpuRenderThread.Queue` conserva el orden de `_owed`, `_closed` y `Observer`. El aviso de la sonda solo mira la fase en reposo. El informe de una fase ya no cuenta en la siguiente.
- **039b**: el paso sale de la celda (1 m con las del juego, como antes). Pasar los `Ca12` a celdas de 2 m es legítimo: son las del juego y la tolerancia no cambia.
- El test va antes que la implementación en las dos historias. El arreglo de `GpuRenderThread` no tiene test unitario porque llama a `RenderingServer`; su evidencia es la sonda.

## Para la principal
- El menor 4 de r363 en `hallazgos-abiertos.md` no se cierra hasta que H1 esté arreglado.
- El hook choca con cualquier sesión sin ventana que espere tests en segundo plano con cambios sin commit en `src/`. No es de esta rama: conviene que no lance tests si ya hay un `dotnet test` en ese worktree.

---
titulo: Revisión del especialista en Godot C#, acequias (dibujo, subida y herramienta)
sistema: produccion
estado: borrador
fecha: 2027-01-01
relacionados:
  - production/stories/obras-hidraulicas/historia-017i-el-agua-de-la-acequia-en-el-valle.md
  - production/informes/revisiones/previa-r1292-017f.md
---
# Especialista Godot C#: acequias (`main`, solo lectura)

Veredicto: APROBADA con 3 hallazgos menores. Ninguno serio ni medio. Sin compilar ni ejecutar: todo sale de leer el código.

## Hallazgos

### M1 (menor, para la 017i): se pierde qué cintas se han rehecho al cambiar el relieve
- `src/Presentation/View/ValleyDitches.cs:121`: `RemakeStale` llama a `Remake(stale)` y descarta la lista; `Frame()` no devuelve nada.
- `src/Presentation/View/ValleyTerrainFeed.cs:143` y `:176`: tampoco se usa lo que devuelve `Apply`.
- Hoy no se ve: la cinta no se dibuja en el valle.
- Escenario al montarla: se terraforma junto a una acequia, la cinta se recalcula y la malla dibujada queda con la altura y el corte viejos.
- Arreglo: en la 017i, entregar los trozos cambiados a un destino que llame a `DitchWaterView.Draw`, y añadir «terraformar junto a una acequia» a sus criterios.

### M2 (menor, para la 017i): rehacer una cinta reserva de más y deja la malla vieja al recolector
- `src/Game/Water/DitchWaterView.cs:79-88`: dos `new[]` por vértice, en el hilo principal.
- `src/Game/Water/DitchWaterView.cs:56-65` y `:91-98`: `ArrayMesh` y `Godot.Collections.Array` sin `Dispose`.
- Escenario: hoy solo la escena de prueba. En el valle, cada obra junto a acequias rehace hasta 9 trozos: basura y memoria de la tarjeta a tirones (no medido).
- Arreglo: escribir los valores por índice; `using var` en el `Array` y en la malla una vez asignada a la instancia.

### M3 (menor, común a caminos, hierba y zanjas): el terreno no libera sus texturas al salir del árbol
- `src/Game/Terrain/Terrain3DView.cs:114-121`: `Dispose` de `_roads`, `_greenery`, `_dug` y `_ditches` solo al reconstruir; no hay `_ExitTree` en ningún `Terrain3DView*.cs`.
- Escenario: cerrar o cambiar la escena del valle deja las capas en manos del finalizador; posible aviso de recursos en uso al salir (sin verificar).
- Arreglo: liberar las cuatro en `_ExitTree`.

## Mirado sin hallazgos
Señales y teclado de `DitchToolNode`, filas de opciones, reservas por fotograma, subida de texturas, hilos de `PreviewWorker`, entrada de clic y Enter.

## No mirado
Sombreadores, `DugTrial*`, lógica sin Godot (`DitchOptions`, `DitchField`, `DitchMirror`, cortadores de la cinta) y nada probado en el juego.

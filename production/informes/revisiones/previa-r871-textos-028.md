# Revisión previa: sesion/r871-textos-028 (historia textos-traducibles 028)

Fecha: 2026-12-26 · Revisor: r872-previa-r871 (solo lectura) · Diff: `main...sesion/r871-textos-028` (`3b608a1b..beef25ba`, 5 commits).

Veredicto: CON DEFECTOS
Hallazgos abiertos: 3
Deuda solucionable pendiente: 3

## Filtro sin modelo
- `comprobar-premisas.ps1`: sin hallazgos. `comprobar-deuda.ps1` (3 archivos de la rama y las 3 herramientas de abajo): sin deuda abierta. `comprobar-historia.ps1` sobre la ficha de la rama: sin problemas.
- No se ha compilado ni pasado tests (encargo de solo lectura). Lo verde es lo que anota la ficha: rápidas antes de la baja (Presentation 2531, Simulation 10150) y `Presentation.Tests` entero después (2545).

## Lo que está bien
- `ClockTextGate`: `Attach` suelta el catálogo anterior, `Detach` deja la puerta sin texto y el cambio de idioma obliga a recomponer. Los tests cubren CA-H028-1 y 2, el mismo idioma, el re-enganche y la baja, y fallarían sin el código.
- `ToolSelectorBar`: marca los textos como viejos y los reescribe en `_Process`; sin reserva por fotograma; baja en `_ExitTree`.
- Historial: `test(...)` antes de cada `feat(...)`. Sin cambios en `Simulation` ni `data/`.

## Hallazgos

### H1 (menor) — Tres herramientas no sueltan la suscripción al idioma
`src/Game/Tools/ToolPanel.cs:158`, `TerrainToolNode.cs:65`, `RoadToolNode.cs:101`: `LanguageChanged += () => …` con lambda anónima, sin `-=` posible.
Escenario: la escena del valle se libera (recarga o vuelta a un menú) y `/root/Texts` sigue vivo; el catálogo retiene los nodos liberados y, en el de terreno, cada cambio de idioma llama a `world.Sight.Refresh()` de la partida anterior. Hoy no ocurre porque la escena no se recarga. La propia sesión lo anota en la ficha y es solucionable.
Arreglo: método con nombre y `-=` en `_ExitTree` (`ToolPanel` no lo tiene; en `RoadToolNode`, dentro de `Unsubscribe`; en `TerrainToolNode`, junto a las bajas de teclas). Con esto la rama llega a 6 archivos de producción: va como historia de arreglo en la misma rama (028b), reclamando los tres (hoy no los reclama nadie). Sin test (nodos de Godot).

### H2 (medio, anterior a la rama) — El rótulo «pendiente» sobre el terreno no se puede leer
Sí es un defecto. En `selector-es-plano-pendiente.png`, junto al trazo azul, el rótulo mide unos 33 × 8 px: se ve una mancha, no la palabra.
Causa: `src/Game/Tools/PlanDrawing.cs:223-231` crea el `Label3D` con tamaño en metros (`label_pixel_size_m` 0,02 × 48 px, `data/game/tools/drawing.jsonc:76-79`), así que encoge con la distancia. `drawing.jsonc:71-72` dice que los textos no se atenúan «so that "pending" is read», y no se lee.
Escenario: con un plano de caminos a medias, el jugador abre «Terreno» y mira desde la altura habitual: el plano queda tenue y su aviso escrito es ilegible. Los rótulos de clase y motivos del plano usan el mismo nodo, y son los que evitan que la validez dependa solo del color. (El selector sí dice «Plano pendiente», pero no cuál es en el terreno.)
No lo introduce la rama, pero lo ha visto su sesión y es solucionable.
Arreglo propuesto: tamaño fijo en pantalla, como el aviso de la zanja (`TerrainToolNode.cs:249-262`, que ya razona que un tamaño en metros no se lee desde arriba), con valor propio en `plan_view` (`data/`, esquema, `PlanViewParameters` y su lectura, `PlanDrawing`), test de datos primero y captura de cerca y de lejos para el usuario. Comprobar que los rótulos de varias líneas no se solapen. Historia de arreglo en la misma rama.
Sin comprobar: `MagnetMarker.cs:57-58` usa también tamaño en metros; no sale en la captura. Mirarlo en la misma captura y arreglarlo si tampoco se lee.

### H3 (menor) — Errata en un comentario nuevo
`src/Game/Valley/ClockTextGate.cs`, resumen de `TextToShow`: «The text to show,or null» (falta el espacio). Lo introduce la rama.

## Apuntado, no es hallazgo
- CA-H028-3 incompleto: falta ver en caliente el cambio a `en` (reloj, dos botones y marca, en pausa). Solo hay captura en español y el juego no tiene control de idioma; el método temporal por `run_script` necesita la confirmación del usuario. La historia sigue `Implementada`; destino: la captura pendiente de su ficha. Por lectura, `WriteTexts` cubre los cuatro textos del selector.

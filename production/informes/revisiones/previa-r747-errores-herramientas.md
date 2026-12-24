# Revisión previa de `sesion/r747-errores-herramientas` (herramientas 018b-2c, 094, 095 y 107)

Fecha: 2026-12-24 · Revisor: sesión `r757-previa-r747` (solo lectura, sin `dotnet` ni Godot) · Diff: `main...8907f42f`

Veredicto: CON DEFECTOS
Hallazgos abiertos: 4
Deuda solucionable pendiente: 2

Los cuatro hallazgos son menores. Las reglas 7 y 15 se cumplen en el uso normal.

## Filtro sin modelo
- `comprobar-premisas.ps1`, `validar-docs.ps1` y `git diff --check`: limpios. `comprobar-historia.ps1 -Rama`: 4 historias, sin problemas.
- Fusión de prueba con `main` (`git merge-tree`): sin conflictos.
- Tests: no ejecutados aquí; se toma el verde de las fichas (ver hallazgo 2).
- TDD: cada historia tiene su `test(...)` antes, con aserción que falla.

## Hallazgos
1. **Menor · `src/Game/Valley/CameraNode.cs:88-92` y `:198`. Un arrastre en curso mueve la cámara al cerrar el diálogo.** Con el diálogo abierto se para `Tick`, pero `OnPointerMoved` sigue llegando a `CameraController.PointerMoved`, que cambia el rig al momento (`CameraGestures.Orbit` y `Pan`). La vista solo se copia en `Tick`.
   Escenario (leído en el código, sin probar en el juego): mantener el botón central para orbitar, pulsar «Descartar» con el izquierdo y mover el ratón. El valle queda quieto, pero al cerrar el diálogo la cámara salta a la vista girada. Incumple la regla 15 («La cámara no se mueve») y CA-H018b2c-5. «Fuera de alcance» solo cubre la rueda y los clics.
   Arreglo: no entregar movimientos mientras la guarda bloquee y cancelar el arrastre al abrirse el diálogo; si solo se ignoran, el siguiente movimiento da el salto entero. Las soltadas siguen pasando. Test antes.
2. **Menor · `historia-107-…:26` (Evidencias). Falta el verde final exigido.** La batería rápida de la solución y las lentas de `Session` y `SimCli` se pasaron con la 095, antes de la 107. La 107 cambia `data/`, el esquema y dos clases de `Presentation`, y solo anota `~Content`, `~Architecture` y `Presentation.Tests ~Tools`.
   Riesgo: un fallo fuera de esas carpetas no se vería hasta integrar.
   Arreglo: tras los demás arreglos, pasar una vez las rápidas de la solución y las lentas de `Content`, `Session` y `SimCli`, y anotarlas.
3. **Menor · `data/game/tools/drawing.jsonc`, `pending_opacity_factor`. El comentario promete más de lo que hace el código.** Dice «every opacity», y `Redraw` (`PlanDrawing.cs`) «it is all drawn faint», pero `PlanMaterials.Fade` no toca los textos: «pendiente» sale con `plan_opacity` entera. Que se lea bien es razonable.
   Arreglo: decir en los dos sitios que el texto no se atenúa. En la ficha 095, «Archivos» y «Decisiones aplicadas» aún dicen que el 0,45 está en el código: actualizarlo.
4. **Menor · `src/Game/Tools/TerrainToolSetup.cs:1-9` y `TerrainToolNode.cs:4`. Restos de la extracción.** Sobran cinco `using` en el primero (`System`, `System.Collections.Generic`, `TheGrass.Game.Input`, `TheGrass.Game.Text`, `TheGrass.Presentation.Text`) y `TheGrass.Content` en el segundo. Además falta el `<param name="Look">`, el único sin documentar.

## Deuda solucionable pendiente
1. **Los mismos valores de diseño siguen en el código.** `TerrainToolNode.cs:24-29` (altura, tamaño y contorno del aviso, y etiqueta del cursor) repite lo que la 107 pasó a `data/`. `MagnetMarker.cs:22-34` (colores, icono y texto) también; la rama no lo toca, pero es la misma deuda. Con TD-519 cerrada ya nadie lo vigila: la 092 y la 097 aún la citan para eso.
   Arreglo: llevarlos a `drawing.jsonc`, junto a `plan_view`.
2. **`GroundUnder` está duplicado** en `RoadToolNode.cs` y `TerrainToolNode.cs`, los dos tocados por la rama. La 097 lo deja «fuera de alcance» y no está en `deuda-tecnica.md`: no tiene destino.
   Arreglo: un ayudante común en `src/Game/Tools`, en un commit `refactor(...)`.

## Apuntado con destino, no cuenta como pendiente
- **TD-534** (EXACTA por `ValleyView.cs`): historia render 041, `Lista`. Pide medir el coste en reposo y una captura propia.
- **Tamaño** de `TerrainToolNode.cs` (329 líneas) y `ValleyView.cs` (338): historia 097, `Lista`, con criterios y captura propios.
- **Zanja pendiente tenue**: historia 096.

## Comprobado sin defectos
- **018b-2c:** la cámara pregunta a la guarda antes de «atrás», así que la tecla que cierra el diálogo no llega a la cámara ni al reloj. Las soltadas pasan siempre. El fondo del diálogo tapa clics y rueda; el terreno ya tenía su guarda.
- **094:** sin herramienta no hay marcas, piezas ni fantasma, y al volver se dan las mismas referencias. Nada se rehace por fotograma.
- **095:** la atenuación va en los materiales, así que cambia aunque la malla sea la misma. Cada `PlanDrawing` tiene los suyos: la zanja no se atenúa con los caminos. Una respuesta que llega estando pendiente no trae textos.
- **107 (TD-519):** los valores coinciden con los de antes (colores redondeados a `#rrggbb`) y el esquema exige y acota todos los campos. Lo que nombra TD-519 (`PivotMarker` y `PlanDrawing`) está pagado.
- **`PieceCutter` y `PlanMarkBuilder`:** traslados sin cambio de comportamiento.
- **Descartado:** `PlanMaterials.cs` salió dentro de un commit funcional; la ficha lo declara y no se reescribe el historial.

## Para la principal
- La 107 no está en la tabla de la épica.
- Capturas del usuario pendientes: CA-H018b2c-4 y 5, y las de la 094, la 095 y la 107.

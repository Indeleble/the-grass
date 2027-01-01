# Revisión previa de `sesion/r747-errores-herramientas` (herramientas 018b-2c, 094, 095 y 107)

Fecha: 2026-12-24 · Revisor: sesión `r757-previa-r747`; repaso: `r764-repaso-r747` (solo lectura, sin `dotnet` ni Godot) · Diff: `main...8907f42f`, repaso `634696ef..8fd447b9`

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

## Filtro sin modelo (repaso, sobre `8fd447b9`)
- `comprobar-premisas.ps1`, `validar-docs.ps1` (1184 archivos) y `git diff --check`: limpios.
- Fusión de prueba con `main` (`git merge-tree`): sin conflictos.
- Tests: no ejecutados aquí; se toma el verde final de la ficha 107 (rápidas: Presentation 2408, Simulation 9327 y 1 omitido; lentas: `Content`, `Session` y `SimCli`; 0 fallos).
- TDD: `634696ef` antes de `73a130d5`, y `78d12ace` antes de `cb1f7fdc`.

## Hallazgos de la primera pasada
1. **Arrastre en curso con el diálogo abierto: resuelto** (`73a130d5`). `CameraNode` cancela el gesto en `_Process` y antes de entregar cada movimiento; `GestureRecognizer.Cancel` anula también la pulsación que aún no arrastra, y la soltada devuelve a reposo. La cámara no restaura ni salta, y el puntero se sigue para el borde de pantalla. Tests en `CameraControllerTests`; el cableado en `Game` solo por captura.
2. **Verde final: resuelto** (anotado en la ficha 107).
3. **Comentario de la atenuación: resuelto** en `drawing.jsonc`, `PlanDrawing.cs` y la ficha 095.
4. **Restos de la extracción: resueltos** (`using` y `<param name="Look">`).

## Deuda de la primera pasada
1. **Valores de diseño en código: resuelta** (`cb1f7fdc`). `magnet_view` y `trench_view` en `drawing.jsonc`, con esquema; los valores coinciden con las constantes anteriores (`#ff7373` es el antiguo 1, 0,45, 0,45 redondeado). En código quedan valores técnicos de la malla.
2. **`GroundUnder` duplicado: resuelta** (`a3759ac0`, `CursorGround.cs`).

Descartado: `Colors.Black` como contorno de la etiqueta del cursor (`TerrainToolNode.cs:51`). Motivo: es el contorno negro de legibilidad, no un parámetro de diseño; su grosor sí está en `data/`.

## Apuntado con destino, no cuenta como pendiente
- **TD-534** (EXACTA por `ValleyView.cs`): historia render 041, `Lista`. Pide medir el coste en reposo y una captura propia.
- **Tamaño** de `TerrainToolNode.cs` (311 líneas) y `ValleyView.cs`: historia 097, `Lista`.
- **Zanja pendiente tenue**: historia 096.

## Para la principal
- La ficha 097 (no está en el diff) quedó desfasada: «Fuera de alcance» aún da `GroundUnder` por duplicado y «Contexto» y CA-H097-1 citan líneas antiguas. Actualizarla al integrar.
- La 107 no está en la tabla de la épica.
- Capturas del usuario pendientes: CA-H018b2c-4 y 5 (arrastrando con el botón central al abrirse «Descartar»), y las de la 094, la 095 y la 107 (incluidas la marca del imán, el aviso de la zanja y el tamaño junto al cursor).

# Revisión previa de `sesion/r922-100` (herramientas 100)

Fecha: 2026-12-27 · Sesión: r923-previa-r922 · Alcance: `git diff main...sesion/r922-100` (`095bf7790`..`2dea209f5`, 3 commits)

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

Repaso corto de la principal (vía corta, 2026-12-27): `e27530b9d` cierra m1 (solo el test del ancla). Aprobada. **No integrar sola:** va junto a la 100b (ver «Para la principal»).

No he encontrado defectos en el código de producción. El único hallazgo es menor, una comprobación que falta en los tests, y cabe en la vía corta.

## Filtro sin modelo
- `comprobar-historia.ps1 -Rama`: sin problemas.
- `comprobar-deuda.ps1 -Rama`: ningún archivo ni carpeta con deuda abierta.
- `comprobar-premisas.ps1 -Ruta src/Presentation/Tools` (en el worktree de r922): sin hallazgos.
- Árbol de r922 limpio; `git merge-tree` con `main`, sin conflictos.
- No se ha compilado ni pasado ningún test (lo pide el encargo). El fallo inicial y el verde final son los que anota la ficha.

## Hallazgos

### m1 · menor · ningún test comprueba que el corte conserva las anclas · ABIERTO
- `PlanHistory.cs`, `StrokeCut.Apply`: el trazo nuevo empieza con `ended.Anchors[^1]`, y `Revert` recupera las anclas con `Load`. Los tests de `ToolPlanTests.StrokeSizes.cs` solo miran puntos y `Size` (`AssertStroke`, `AssertCurrent`).
- Escenario: si alguien cambia `ended.Anchors[^1]` por `default`, ningún test del corte lo detecta y el trazo nuevo pierde el enlace del punto de unión.
- Hoy no se nota en el juego: solo la zanja da valores al plano y sus clics no llevan ancla.
- Arreglo: un test con ancla en P2 que corte, compruebe el ancla en los dos trazos, deshaga y la compruebe en el trazo recuperado. Unas 12 líneas, sin tocar producción.

## Comprobado y sin hallazgo
- **Corte (CA-1 a CA-4).** El valor se lee solo desde el segundo punto; con un punto lo fija y con dos o más corta si es distinto. Cambiar la opción no toca el contenido. `FinishStroke` toma el `Size` del trazo en curso.
- **Separación mínima.** `Place` la comprueba antes de decidir el corte: un clic demasiado cercano no corta ni deja paso.
- **Deshacer y rehacer (CA-5, CA-7, CA-11).** El corte es un solo paso y guarda el trazo terminado y el valor del clic. `PointPlaced.Revert` solo anula el `Size` si lo fijó ese punto. El punto que abre el trazo nuevo no es un paso propio, así que nunca queda suelto.
- **Esc (CA-6).** `UndoLastPoint` reconoce `StrokeCut`. Con un plano devuelto detrás, `Remove(ended)` quita el trazo por referencia y no toca los devueltos.
- **Reabrir y cortar.** Esc deshace primero el corte y después la reapertura, así que el índice guardado en `StrokeReopened` sigue valiendo.
- **Caminos (CA-9).** Solo `TrenchOptions` registra una fuente, y se crea solo con el plano de terreno (`ValleyView.cs:189`). Sin fuente, `Size` es nulo y el camino de código es el de antes.
- **Descartar y confirmar.** `ClearCurrent` borra el `Size` en curso. La cola guarda los `PlanStroke`, que ya llevan su valor para la 100b.
- **TDD.** `095bf7790` (tests y firmas sin comportamiento) va antes de `da9054fb8`; los fallos anotados son de aserción.
- **Alcance.** Los 4 archivos de producción previstos. Solo Presentation, sin Godot, sin valores de diseño, identificadores en inglés. Hash y soak: no aplica.
- **Decisiones propias.** `SizeStrokesWith` y `StrokeSize` siguen la ficha. Que un arco también cortaría en un plano con fuente está declarado y hoy no puede ocurrir.

## Estado intermedio previsto (no cuenta como hallazgo)
Con la 100 sola, la consulta, el comando, la región y el dibujo siguen usando el valor vigente para todos los trazos (`TerrainPlanController.cs:156` y `:218`, `TrenchSight.cs:116`). Tras ensanchar y poner otro punto, lo ya puesto se enviaría con el ancho nuevo. Lo recogen CA-H100b-1, 2, 7 y 8.

## Deuda que queda apuntada
Ninguna de esta rama.

## Para la principal
- **La 099 bloquea el par.** La 100b depende de la 099, que sigue en `Lista`: `TerraformingPlan` aún lleva un solo ancho y una sola profundidad. Orden: 099, después 100b, y la 100 se integra junto a la 100b, no antes.
- **Fichas 088d2 y 089b.** Añaden `WallOptions` y `FillOptions` «como `TrenchOptions`», pero no dicen qué fuente de valor usa el plano de terreno. Tal como está, sus trazos nacerían con el ancho y la profundidad de la zanja. Conviene añadirles un criterio antes de darlas por `Lista`; hoy están bloqueadas.
- La captura es la de la 100b. La 100 no pasa a `Hecha` antes que ella.

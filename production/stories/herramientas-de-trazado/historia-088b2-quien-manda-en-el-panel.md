# Historia 088b2: Quién manda en el panel: el estado que se muestra y a quién van sus botones

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`), bloque «Herramienta de terreno (H3)»
> **Estado**: Lista (tras 088b)
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-23 (r683: sin cambios de alcance; la captura es la de la zanja, 088c)

## Contexto
**Origen**: revisión previa de r680 (hallazgo 1). El panel es uno solo para las dos herramientas (`ToolPanel`), pero `RoadToolSession` (`src/Game/Tools/RoadToolSession.cs:20-23`) cablea Deshacer, Rehacer, Descartar y Confirmar del panel siempre a `RoadToolFeed`, y `Frame` (`:30-46`) le escribe el estado también con la herramienta de caminos cerrada. Con la de terreno abierta, «Confirmar» confirmaría caminos y un cambio en la cola de caminos pisaría el panel. La decisión no se puede probar en `Game` (usa Godot y no hay `Game.Tests`), así que se saca a `Presentation`.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 2, 4 y 5 (panel de la herramienta activa).
**Pruebas**: CA-03d (el panel y los botones, la parte de la herramienta activa).
**Requisitos**: TR-trazado-010.
**ADR**: ADR-0011 (aprobado), `Presentation` sin Godot; ADR-0016 (aprobado), D6.
**Ensamblado**: Presentation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] `ActivePanelSource` (clase pura): dada la herramienta activa (`ToolKind`) y las fuentes de cada herramienta (resumen, calculando, hay plano, deshacer, rehacer, cola, resultado), devuelve el estado de la activa y a quién van los botones (`Roads`, `Terrain` o nadie). Test antes que la implementación (aserción que falla: con `ToolKind.Terrain` activa y un cambio en la cola de caminos, el estado devuelto es el de terreno y los botones van a `Terrain`).
- [ ] Con ninguna herramienta de plano abierta, el estado es el vacío y los botones no van a nadie (no confirman ni descartan caminos).
- [ ] Al pasar de una herramienta a otra el estado cambia en el mismo fotograma y no queda el de la anterior.
- [ ] Cableado (sin test: lo verifica la captura de la 088c): `RoadToolSession` solo reenvía los botones y escribe el panel si `ActivePanelSource` le da el turno; `TerrainToolSession`, que nace en la 088c, hace lo mismo allí.

## Archivos
Producción: 3 (≤ 5).
- src/Presentation/Tools/ActivePanelSource.cs (nuevo)
- src/Game/Tools/RoadToolSession.cs (usa la clase; deja de escribir el panel con su herramienta cerrada; los botones solo si le toca)
- src/Game/Valley/ValleyView.cs (le da la clase a las dos sesiones; si 088c ya lo ha tocado, en serie)
Tests: `tests/Presentation.Tests/Tools/ActivePanelSourceTests.cs` (nuevo).

## Fuera de alcance
- La sesión del terreno y su dibujo (088c).

## Deuda
- `comprobar-deuda.ps1`: CARPETA TD-519 en `src/Game/Tools/`: no se cumple aquí.

## Qué cambia en el hash, la huella y el soak
Nada. Sin soak.

## Dependencias
- Depende de: 088b (el controlador de terreno que da su estado).
- Desbloquea: 088c.
- En serie con: cualquier historia que toque `ValleyView.cs` o `RoadToolSession.cs`.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: lo visible es de la 088c)
- [ ] /revisar-codigo aprobado.
